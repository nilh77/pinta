using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Media.Contracts;
using Pinta.Modules.Notifications.Contracts;
using Pinta.Modules.Support.Data;
using Pinta.Modules.Support.Domain;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Http;
using Pinta.SharedKernel.Time;

namespace Pinta.Modules.Support.Features;

public sealed record ScreenshotUploadRequest(string ContentType, long SizeBytes);

public sealed record CreateTicketRequest(string Message, string? Page, string? UserAgent, Guid? ScreenshotFileId);

public sealed record TicketMessageRequest(string Text);

public sealed record TicketMessageDto(Guid Id, bool FromStaff, string Text, DateTimeOffset CreatedAt);

public sealed record TicketSummary(Guid Id, TicketStatus Status, string FirstLine, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record TicketDetail(
    Guid Id, TicketStatus Status, DateTimeOffset CreatedAt, DateTimeOffset? ClosedAt, StoredFile? Screenshot, IReadOnlyList<TicketMessageDto> Messages);

public sealed record AdminTicketSummary(
    Guid Id, TicketStatus Status, string UserName, string UserEmail, TicketRole Role, string FirstLine, int Messages, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record AdminTicketDetail(
    Guid Id, TicketStatus Status, string UserName, string UserEmail, TicketRole Role, string? Page, string? UserAgent, DateTimeOffset CreatedAt,
    DateTimeOffset? ClosedAt, StoredFile? Screenshot, IReadOnlyList<TicketMessageDto> Messages);

internal sealed class ScreenshotUploadValidator : AbstractValidator<ScreenshotUploadRequest>
{
    public ScreenshotUploadValidator()
    {
        RuleFor(r => r.ContentType).NotEmpty().MaximumLength(100);
        RuleFor(r => r.SizeBytes).GreaterThan(0);
    }
}

internal sealed class CreateTicketValidator : AbstractValidator<CreateTicketRequest>
{
    public CreateTicketValidator()
    {
        RuleFor(r => r.Message).NotNull().Must(m => m!.Trim().Length is >= SupportTicket.MinDescription and <= SupportTicket.MaxText)
            .WithMessage($"Between {SupportTicket.MinDescription} and {SupportTicket.MaxText} characters.");
        RuleFor(r => r.Page).MaximumLength(SupportTicket.MaxContext);
        RuleFor(r => r.UserAgent).MaximumLength(SupportTicket.MaxContext);
    }
}

internal sealed class TicketMessageValidator : AbstractValidator<TicketMessageRequest>
{
    public TicketMessageValidator() =>
        RuleFor(r => r.Text).NotNull().Must(t => t!.Trim().Length is >= 1 and <= SupportTicket.MaxText)
            .WithMessage($"Between 1 and {SupportTicket.MaxText} characters.");
}

/// <summary>Support tickets (T1.1, T1.2, A6.1).</summary>
internal static class TicketEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var user = app.MapGroup("/api/support").WithTags("Support")
            .RequireAuthorization(policy => policy.RequireRole(RoleNames.Client, RoleNames.Painter));
        user.MapPost("/screenshot-url", ScreenshotUploadAsync).WithName("CreateSupportScreenshotUpload")
            .WithValidation<ScreenshotUploadRequest>().RequireRateLimiting(RateLimitPolicies.Uploads)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge).ProducesProblem(StatusCodes.Status415UnsupportedMediaType);
        user.MapPost("/tickets", CreateAsync).WithName("CreateSupportTicket").WithValidation<CreateTicketRequest>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        user.MapGet("/tickets", ListOwnAsync).WithName("ListMySupportTickets");
        user.MapGet("/tickets/{id:guid}", OwnDetailAsync).WithName("GetMySupportTicket").ProducesProblem(StatusCodes.Status404NotFound);
        user.MapPost("/tickets/{id:guid}/messages", ReplyAsync).WithName("ReplySupportTicket").WithValidation<TicketMessageRequest>()
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        var admin = app.MapGroup("/api/admin/tickets").WithTags("Admin support")
            .RequireAuthorization(policy => policy.RequireRole(RoleNames.Admin));
        admin.MapGet("", AdminListAsync).WithName("ListSupportTickets");
        admin.MapGet("/{id:guid}", AdminDetailAsync).WithName("GetSupportTicket").ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPost("/{id:guid}/messages", AnswerAsync).WithName("AnswerSupportTicket").WithValidation<TicketMessageRequest>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPost("/{id:guid}/close", CloseAsync).WithName("CloseSupportTicket").ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPost("/{id:guid}/reopen", ReopenAsync).WithName("ReopenSupportTicket").ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<SignedUpload>, ProblemHttpResult>> ScreenshotUploadAsync(
        ScreenshotUploadRequest request, HttpContext http, IMediaService media, CancellationToken ct)
    {
        var (upload, refusal) = await media.CreateOwnedUploadAsync(new OwnedUploadRequest(
            MediaContext.SupportScreenshot, http.User.GetUserId()!.Value, null, null, request.ContentType, request.SizeBytes), ct);
        return refusal switch
        {
            UploadRefusal.UnsupportedType => ApiProblem.Create(StatusCodes.Status415UnsupportedMediaType, ErrorCodes.UnsupportedMediaType),
            UploadRefusal.TooLarge => ApiProblem.Create(StatusCodes.Status413PayloadTooLarge, ErrorCodes.FileTooLarge),
            _ => TypedResults.Ok(upload!),
        };
    }

    private static async Task<Results<Created<TicketDetail>, ProblemHttpResult>> CreateAsync(
        CreateTicketRequest request, HttpContext http, SupportDbContext db, IMediaService media, INotifier notifier, IUserDirectory users,
        TimeProvider clock, CancellationToken ct)
    {
        var userId = http.User.GetUserId()!.Value;
        var now = clock.GetUtcNow();
        // T1.1: five a day, counted from Lisbon's midnight.
        var today = BusinessDays.Today(clock).ToDateTime(TimeOnly.MinValue);
        var dayStart = new DateTimeOffset(today, BusinessDays.Lisbon.GetUtcOffset(today));
        if (await db.Tickets.CountAsync(t => t.UserId == userId && t.CreatedAt >= dayStart, ct) >= SupportTicket.DailyLimit)
        {
            return ApiProblem.Create(StatusCodes.Status429TooManyRequests, ErrorCodes.RateLimited);
        }

        StoredFile? screenshot = null;
        if (request.ScreenshotFileId is { } fileId)
        {
            screenshot = (await media.ConfirmOwnedAsync([fileId], userId, null, null, MediaContext.SupportScreenshot, ct)).SingleOrDefault();
            if (screenshot is null)
            {
                return ApiProblem.Validation(new Dictionary<string, string[]> { ["screenshotFileId"] = ["The screenshot was not uploaded."] });
            }
        }

        var ticket = new SupportTicket
        {
            UserId = userId,
            Role = http.User.IsInRole(RoleNames.Painter) ? TicketRole.Painter : TicketRole.Client,
            Page = Blank(request.Page),
            UserAgent = Blank(request.UserAgent),
            ScreenshotFileId = screenshot?.Id,
            CreatedAt = now,
        };
        ticket.Add(userId, fromStaff: false, request.Message, now);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(ct);

        var name = (await users.FindAsync(userId, ct))?.Name;
        await notifier.NotifyAdminsAsync(AdminNotice(NotificationKind.TicketOpened, ticket, name), ct);
        return TypedResults.Created($"/api/support/tickets/{ticket.Id}", ToDetail(ticket, screenshot));
    }

    private static async Task<Ok<TicketSummary[]>> ListOwnAsync(HttpContext http, SupportDbContext db, CancellationToken ct)
    {
        var userId = http.User.GetUserId()!.Value;
        var tickets = await db.Tickets.AsNoTracking().Include(t => t.Messages).Where(t => t.UserId == userId)
            .OrderBy(t => t.Status).ThenByDescending(t => t.UpdatedAt).ToListAsync(ct);
        return TypedResults.Ok(tickets.Select(t => new TicketSummary(t.Id, t.Status, FirstLine(t), t.CreatedAt, t.UpdatedAt)).ToArray());
    }

    private static async Task<Results<Ok<TicketDetail>, ProblemHttpResult>> OwnDetailAsync(
        Guid id, HttpContext http, SupportDbContext db, IMediaService media, CancellationToken ct)
    {
        var ticket = await FindAsync(db, id, http.User.GetUserId(), tracked: false, ct);
        return ticket is null ? NotFound() : TypedResults.Ok(ToDetail(ticket, await ScreenshotAsync(ticket, media, ct)));
    }

    private static async Task<Results<Ok<TicketDetail>, ProblemHttpResult>> ReplyAsync(
        Guid id, TicketMessageRequest request, HttpContext http, SupportDbContext db, IMediaService media, INotifier notifier, IUserDirectory users,
        TimeProvider clock, CancellationToken ct)
    {
        var userId = http.User.GetUserId()!.Value;
        var ticket = await FindAsync(db, id, userId, tracked: true, ct);
        if (ticket is null)
        {
            return NotFound();
        }

        if (ticket.Status == TicketStatus.Closed)
        {
            return ApiProblem.Create(StatusCodes.Status409Conflict, ErrorCodes.InvalidTransition);
        }

        db.Messages.Add(ticket.Add(userId, fromStaff: false, request.Text, clock.GetUtcNow()));
        await db.SaveChangesAsync(ct);
        await notifier.NotifyAdminsAsync(AdminNotice(NotificationKind.TicketReplied, ticket, (await users.FindAsync(userId, ct))?.Name), ct);
        return TypedResults.Ok(ToDetail(ticket, await ScreenshotAsync(ticket, media, ct)));
    }

    private static async Task<Ok<AdminTicketSummary[]>> AdminListAsync(
        [FromQuery] string? status, SupportDbContext db, IUserDirectory users, CancellationToken ct)
    {
        var wanted = status == "closed" ? TicketStatus.Closed : TicketStatus.Open;
        var tickets = await db.Tickets.AsNoTracking().Include(t => t.Messages).Where(t => t.Status == wanted)
            .OrderBy(t => t.CreatedAt).ToListAsync(ct);
        var people = (await users.FindManyAsync([.. tickets.Select(t => t.UserId).Distinct()], ct)).ToDictionary(u => u.Id);
        return TypedResults.Ok(tickets.Select(t =>
        {
            var person = people.GetValueOrDefault(t.UserId);
            return new AdminTicketSummary(t.Id, t.Status, person?.Name ?? "", person?.Email ?? "", t.Role, FirstLine(t), t.Messages.Count,
                t.CreatedAt, t.UpdatedAt);
        }).ToArray());
    }

    private static async Task<Results<Ok<AdminTicketDetail>, ProblemHttpResult>> AdminDetailAsync(
        Guid id, SupportDbContext db, IMediaService media, IUserDirectory users, CancellationToken ct)
    {
        var ticket = await FindAsync(db, id, null, tracked: false, ct);
        return ticket is null ? NotFound() : TypedResults.Ok(await ToAdminDetailAsync(ticket, media, users, ct));
    }

    private static async Task<Results<Ok<AdminTicketDetail>, ProblemHttpResult>> AnswerAsync(
        Guid id, TicketMessageRequest request, HttpContext http, SupportDbContext db, IMediaService media, IUserDirectory users,
        INotifier notifier, IEmailQueue emails, WebLinks links, TimeProvider clock, CancellationToken ct)
    {
        var ticket = await FindAsync(db, id, null, tracked: true, ct);
        if (ticket is null)
        {
            return NotFound();
        }

        var message = ticket.Add(http.User.GetUserId()!.Value, fromStaff: true, request.Text, clock.GetUtcNow());
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);

        var audience = ticket.Role == TicketRole.Painter ? NoticeAudience.Painter : NoticeAudience.Client;
        await notifier.NotifyAsync([ticket.UserId], new Notice(NotificationKind.TicketAnswered, audience, Data: TicketData(ticket, null)), ct);
        if (await users.FindAsync(ticket.UserId, ct) is { } person)
        {
            await emails.EnqueueAsync(new TicketAnsweredEmail(person.Email, person.Locale, person.Name, message.Text, links.Support(person.Locale)), ct);
        }

        return TypedResults.Ok(await ToAdminDetailAsync(ticket, media, users, ct));
    }

    private static Task<Results<Ok<AdminTicketDetail>, ProblemHttpResult>> CloseAsync(
        Guid id, SupportDbContext db, IMediaService media, IUserDirectory users, TimeProvider clock, CancellationToken ct) =>
        SetStatusAsync(id, TicketStatus.Closed, db, media, users, clock, ct);

    private static Task<Results<Ok<AdminTicketDetail>, ProblemHttpResult>> ReopenAsync(
        Guid id, SupportDbContext db, IMediaService media, IUserDirectory users, TimeProvider clock, CancellationToken ct) =>
        SetStatusAsync(id, TicketStatus.Open, db, media, users, clock, ct);

    private static async Task<Results<Ok<AdminTicketDetail>, ProblemHttpResult>> SetStatusAsync(
        Guid id, TicketStatus to, SupportDbContext db, IMediaService media, IUserDirectory users, TimeProvider clock, CancellationToken ct)
    {
        var ticket = await FindAsync(db, id, null, tracked: true, ct);
        if (ticket is null)
        {
            return NotFound();
        }

        // Closing or reopening twice changes nothing.
        if (ticket.Status != to)
        {
            if (to == TicketStatus.Closed)
            {
                ticket.Close(clock.GetUtcNow());
            }
            else
            {
                ticket.Reopen(clock.GetUtcNow());
            }

            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(await ToAdminDetailAsync(ticket, media, users, ct));
    }

    private static async Task<SupportTicket?> FindAsync(SupportDbContext db, Guid id, Guid? ownerId, bool tracked, CancellationToken ct)
    {
        var tickets = db.Tickets.Include(t => t.Messages).Where(t => t.Id == id && (ownerId == null || t.UserId == ownerId));
        return await (tracked ? tickets : tickets.AsNoTracking()).SingleOrDefaultAsync(ct);
    }

    private static async Task<StoredFile?> ScreenshotAsync(SupportTicket ticket, IMediaService media, CancellationToken ct) =>
        ticket.ScreenshotFileId is { } fileId ? (await media.FindAsync([fileId], ct)).SingleOrDefault() : null;

    private static async Task<AdminTicketDetail> ToAdminDetailAsync(SupportTicket t, IMediaService media, IUserDirectory users, CancellationToken ct)
    {
        var person = await users.FindAsync(t.UserId, ct);
        return new AdminTicketDetail(t.Id, t.Status, person?.Name ?? "", person?.Email ?? "", t.Role, t.Page, t.UserAgent, t.CreatedAt, t.ClosedAt,
            await ScreenshotAsync(t, media, ct), Messages(t));
    }

    private static TicketDetail ToDetail(SupportTicket t, StoredFile? screenshot) =>
        new(t.Id, t.Status, t.CreatedAt, t.ClosedAt, screenshot, Messages(t));

    private static IReadOnlyList<TicketMessageDto> Messages(SupportTicket t) =>
        [.. t.Messages.OrderBy(m => m.CreatedAt).Select(m => new TicketMessageDto(m.Id, m.FromStaff, m.Text, m.CreatedAt))];

    private static string FirstLine(SupportTicket t)
    {
        var text = t.Messages.OrderBy(m => m.CreatedAt).FirstOrDefault()?.Text ?? "";
        var line = text.Split('\n', 2)[0].Trim();
        return line.Length > 120 ? $"{line[..120]}…" : line;
    }

    private static Notice AdminNotice(NotificationKind kind, SupportTicket ticket, string? name) =>
        new(kind, NoticeAudience.Admin, Data: TicketData(ticket, name));

    private static Dictionary<string, string> TicketData(SupportTicket ticket, string? name)
    {
        var data = new Dictionary<string, string> { ["ticketId"] = ticket.Id.ToString() };
        if (name is not null)
        {
            data["name"] = name;
        }

        return data;
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ProblemHttpResult NotFound() => ApiProblem.Create(StatusCodes.Status404NotFound, ErrorCodes.NotFound);
}
