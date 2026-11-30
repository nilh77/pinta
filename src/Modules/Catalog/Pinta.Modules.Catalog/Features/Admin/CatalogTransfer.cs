using System.Text.RegularExpressions;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Pinta.Modules.Catalog.Data;
using Pinta.Modules.Catalog.Domain;
using Pinta.Modules.Catalog.Features.Coverage;
using Pinta.Modules.Catalog.Features.Settings;
using Pinta.Modules.Catalog.Resources;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Http;
using Pinta.SharedKernel.Text;

namespace Pinta.Modules.Catalog.Features.Admin;

/// <summary>A room type in a catalog file: its suggested paint by key, because ids differ between databases.</summary>
public sealed record RoomTypeExport(string Key, LocalizedTextDto Name, RoomSizesDto Sizes, string SuggestedPaintKey, bool IsActive);

/// <summary>
/// The whole price catalog as one file (A1.9): lists by key, coverage by postal prefix and the global settings.
/// Items carry no id or version; the import matches them by key.
/// </summary>
public sealed record CatalogFileDto(
    int Format,
    DateTimeOffset ExportedAt,
    PaintRequest[] Paints,
    SurfaceTypeRequest[] SurfaceTypes,
    RoomTypeExport[] RoomTypes,
    ModifierRequest[] Modifiers,
    ExtraItemRequest[] ExtraItems,
    CoverageAreaRequest[] CoverageAreas,
    SettingsDto Settings);

/// <summary>How many items of each list the import created and updated.</summary>
public sealed record CatalogImportResultDto(int Created, int Updated);

internal sealed class CatalogFileValidator : AbstractValidator<CatalogFileDto>
{
    public CatalogFileValidator()
    {
        RuleFor(f => f.Format).Equal(CatalogTransfer.Format);
        RuleFor(f => f.Paints).NotNull();
        RuleForEach(f => f.Paints).SetValidator(new PaintRequestValidator()).ChildRules(Key<PaintRequest>);
        RuleFor(f => f.SurfaceTypes).NotNull();
        RuleForEach(f => f.SurfaceTypes).SetValidator(new SurfaceTypeRequestValidator()).ChildRules(Key<SurfaceTypeRequest>);
        RuleFor(f => f.RoomTypes).NotNull();
        RuleForEach(f => f.RoomTypes).ChildRules(room =>
        {
            room.RuleFor(r => r.Key).Matches(CatalogRules.KeyPattern).WithMessage(_ => CatalogMessages.Get("key_format"));
            room.RuleFor(r => r.Name).Name();
            room.RuleFor(r => r.Sizes).NotNull().SetValidator(new RoomSizesValidator());
            room.RuleFor(r => r.SuggestedPaintKey).NotEmpty();
        });
        RuleFor(f => f.Modifiers).NotNull();
        RuleForEach(f => f.Modifiers).SetValidator(new ModifierRequestValidator()).ChildRules(modifier =>
            modifier.RuleFor(m => m.Key).Must(k => k is not null && Modifiers.OccupancyKeys.Contains(k))
                .WithMessage(_ => CatalogMessages.Get("occupancy_key")));
        RuleFor(f => f.ExtraItems).NotNull();
        RuleForEach(f => f.ExtraItems).SetValidator(new ExtraItemRequestValidator()).ChildRules(Key<ExtraItemRequest>);
        RuleFor(f => f.CoverageAreas).NotNull();
        RuleForEach(f => f.CoverageAreas).SetValidator(new CoverageAreaRequestValidator()).ChildRules(area =>
            area.RuleFor(a => a.PostalPrefix).Must(p => p is { Length: 4 } && p.All(char.IsAsciiDigit))
                .WithMessage(_ => CatalogMessages.Get("prefix_format")));
        RuleFor(f => f.Settings).NotNull().SetValidator(new SettingsDtoValidator());
    }

    private static void Key<T>(InlineValidator<T> item)
        where T : ICatalogItemRequest =>
        item.RuleFor(i => i.Key).Must(k => k is not null && Regex.IsMatch(k, CatalogRules.KeyPattern))
            .WithMessage(_ => CatalogMessages.Get("key_format"));
}

/// <summary>
/// GET /api/admin/catalog/export and POST /api/admin/catalog/import — move the price catalog between environments
/// (A1.9), e.g. from Demo to Production. The import upserts by key, overwrites the settings and never deletes.
/// </summary>
internal static class CatalogTransfer
{
    public const int Format = 1;

    public static void Map(RouteGroupBuilder catalog)
    {
        catalog.MapGet("/export", ExportAsync).WithName("ExportCatalog");
        catalog.MapPost("/import", ImportAsync).RequireRecentAuthentication().WithValidation<CatalogFileDto>().WithName("ImportCatalog");
    }

    private static async Task<Ok<CatalogFileDto>> ExportAsync(CatalogDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var paints = await Ordered(db.Paints).ToListAsync(cancellationToken);
        var paintKeys = paints.ToDictionary(p => p.Id, p => p.Key);
        var surfaces = await Ordered(db.SurfaceTypes).ToListAsync(cancellationToken);
        var rooms = await Ordered(db.RoomTypes).ToListAsync(cancellationToken);
        var modifiers = await Ordered(db.Modifiers).ToListAsync(cancellationToken);
        var extras = await Ordered(db.ExtraItems).ToListAsync(cancellationToken);
        var areas = await db.CoverageAreas.AsNoTracking().OrderBy(a => a.PostalPrefix).ToListAsync(cancellationToken);
        var settings = await db.Settings.AsNoTracking().SingleAsync(cancellationToken);

        return TypedResults.Ok(new CatalogFileDto(
            Format,
            clock.GetUtcNow(),
            [.. paints.Select(p => new PaintRequest(p.Key, LocalizedTextDto.From(p.Name), Money.ToCents(p.PricePerLitre),
                p.CoverageM2PerLitre, p.Coats, p.IsActive, null))],
            [.. surfaces.Select(s => new SurfaceTypeRequest(s.Key, LocalizedTextDto.From(s.Name), Money.ToCents(s.ClientRatePerM2),
                Money.ToCents(s.PainterRatePerM2), s.DifficultyFactor, s.IsActive, null))],
            [.. rooms.Select(r => new RoomTypeExport(r.Key, LocalizedTextDto.From(r.Name), RoomTypes.ToDto(r.Sizes),
                paintKeys[r.SuggestedPaintId], r.IsActive))],
            [.. modifiers.Select(m => new ModifierRequest(m.Key, LocalizedTextDto.From(m.Name), m.Factor, m.IsActive, null))],
            [.. extras.Select(x => new ExtraItemRequest(x.Key, LocalizedTextDto.From(x.Name), Money.ToCents(x.ClientPrice),
                Money.ToCents(x.PainterPay), x.IsActive, null))],
            [.. areas.Select(a => new CoverageAreaRequest(a.PostalPrefix, a.Municipality, a.IsActive, null))],
            SettingsEndpoints.ToDto(settings)));
    }

    private static async Task<Results<Ok<CatalogImportResultDto>, ProblemHttpResult>> ImportAsync(
        CatalogFileDto file, CatalogDbContext db, TimeProvider clock, HttpContext http, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var userId = http.User.GetUserId();
        var created = 0;
        var updated = 0;

        void Count(bool isNew)
        {
            if (isNew)
            {
                created++;
            }
            else
            {
                updated++;
            }
        }

        async Task Upsert<TEntity, TRequest, TDto>(CatalogCrud<TEntity, TRequest, TDto> crud, IEnumerable<TRequest> requests)
            where TEntity : CatalogEntity
            where TRequest : ICatalogItemRequest
            where TDto : notnull
        {
            var existing = await db.Set<TEntity>().ToDictionaryAsync(e => e.Key, cancellationToken);
            foreach (var request in requests)
            {
                var isNew = !existing.TryGetValue(request.Key!, out var entity);
                if (entity is null)
                {
                    entity = crud.Create(request);
                    db.Add(entity);
                    existing[entity.Key] = entity;
                }

                crud.Apply(request, entity);
                entity.Stamp(now, userId);
                Count(isNew);
            }
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await Upsert(Paints.Crud, file.Paints);
        await Upsert(SurfaceTypes.Crud, file.SurfaceTypes);
        await Upsert(Modifiers.Crud, file.Modifiers);
        await Upsert(ExtraItems.Crud, file.ExtraItems);
        await db.SaveChangesAsync(cancellationToken);

        // Room types point at their suggested paint, which must exist and be active once the paints are in.
        var activePaints = await db.Paints.Where(p => p.IsActive).ToDictionaryAsync(p => p.Key, p => p.Id, cancellationToken);
        var errors = new Dictionary<string, string[]>();
        var rooms = new List<RoomTypeRequest>();
        for (var i = 0; i < file.RoomTypes.Length; i++)
        {
            var room = file.RoomTypes[i];
            if (!activePaints.TryGetValue(room.SuggestedPaintKey, out var paintId))
            {
                errors[$"roomTypes[{i}].suggestedPaintKey"] = [CatalogMessages.Get("suggested_paint_inactive")];
                continue;
            }

            rooms.Add(new RoomTypeRequest(room.Key, room.Name, room.Sizes, paintId, room.IsActive, null));
        }

        if (errors.Count > 0)
        {
            return ApiProblem.Validation(errors);
        }

        await Upsert(RoomTypes.Crud, rooms);

        var areas = await db.CoverageAreas.ToDictionaryAsync(a => a.PostalPrefix, cancellationToken);
        foreach (var request in file.CoverageAreas)
        {
            var isNew = !areas.TryGetValue(request.PostalPrefix!, out var area);
            if (area is null)
            {
                area = new CoverageArea { PostalPrefix = request.PostalPrefix!, Municipality = request.Municipality.Trim() };
                db.CoverageAreas.Add(area);
                areas[area.PostalPrefix] = area;
            }

            area.Municipality = request.Municipality.Trim();
            area.IsActive = request.IsActive;
            area.Stamp(now, userId);
            Count(isNew);
        }

        // Production starts without the demo seed, so its catalog (settings row included) may be empty.
        var settings = await db.Settings.SingleOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new PricingSettings();
            db.Settings.Add(settings);
        }

        SettingsEndpoints.Apply(file.Settings, settings);
        settings.Stamp(now, userId);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return TypedResults.Ok(new CatalogImportResultDto(created, updated));
    }

    private static IQueryable<T> Ordered<T>(DbSet<T> set)
        where T : CatalogEntity =>
        set.AsNoTracking().OrderBy(e => e.CreatedAt).ThenBy(e => e.Key);
}
