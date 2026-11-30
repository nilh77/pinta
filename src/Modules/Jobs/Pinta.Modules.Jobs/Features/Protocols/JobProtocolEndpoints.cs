using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Jobs.Contracts;
using Pinta.Modules.Jobs.Data;
using Pinta.Modules.Jobs.Domain;
using Pinta.Modules.Jobs.Features.Shared;
using Pinta.Modules.Media.Contracts;
using Pinta.Modules.Painters.Contracts;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Http;

namespace Pinta.Modules.Jobs.Features.Protocols;

public enum ProtocolStatus
{
    Pending,
    Uploaded,
    ReceivedInPerson,
}

/// <summary>One signature of the protocol (P2.3). <see cref="Missing"/>: due by now and not received.</summary>
public sealed record ProtocolSignature(
    ProtocolStatus Status, DateTimeOffset? ReceivedAt, string? ReceivedBy, bool CanReceive, bool Missing, IReadOnlyList<StoredFile> Files);

/// <summary>The delivery signature at the top level (as before P2.3) and the start signature in <see cref="Start"/>.</summary>
public sealed record JobProtocolReceipt(
    ProtocolStatus Status, DateTimeOffset? ReceivedAt, string? ReceivedBy, bool CanReceive, bool Missing, IReadOnlyList<StoredFile> Files,
    ProtocolSignature Start);

/// <summary>What the client sees of a signature: whether it is in and the signed files.</summary>
public sealed record ClientProtocolSignature(ProtocolStatus Status, DateTimeOffset? ReceivedAt, IReadOnlyList<StoredFile> Files);

public sealed record ClientJobProtocol(ClientProtocolSignature Start, ClientProtocolSignature Delivery);

public sealed record ProtocolUploadRequest(string ContentType, long SizeBytes);
public sealed record ProtocolSubmission(IReadOnlyList<Guid> FileIds);

internal sealed class ProtocolUploadValidator : AbstractValidator<ProtocolUploadRequest>
{
    public ProtocolUploadValidator()
    {
        RuleFor(request => request.ContentType).NotEmpty().MaximumLength(100);
        RuleFor(request => request.SizeBytes).GreaterThan(0);
    }
}

internal sealed class ProtocolSubmissionValidator : AbstractValidator<ProtocolSubmission>
{
    public ProtocolSubmissionValidator() => RuleFor(request => request.FileIds).NotEmpty()
        .Must(ids => ids is { Count: <= 4 } && ids.Distinct().Count() == ids.Count);
}

internal static class JobProtocolEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/admin/jobs/{id:guid}/protocol").WithTags("Admin jobs")
            .RequireAuthorization(policy => policy.RequireRole(RoleNames.Admin));
        var painter = app.MapGroup("/api/painter/jobs/{id:guid}/protocol").WithTags("Painter")
            .RequireAuthorization(policy => policy.RequireRole(RoleNames.Painter));

        app.MapGet("/api/jobs/{id:guid}/protocol", ClientGetAsync).WithTags("Client jobs").WithName("GetClientJobProtocol")
            .RequireAuthorization(policy => policy.RequireRole(RoleNames.Client)).ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapGet("", GetAsync).WithName("GetAdminJobProtocol");
        painter.MapGet("", GetAsync).WithName("GetPainterJobProtocol");
        admin.MapGet("/pdf", DownloadAsync).WithName("DownloadAdminJobProtocol")
            .Produces<byte[]>(StatusCodes.Status200OK, "application/pdf").ProducesProblem(StatusCodes.Status404NotFound);
        painter.MapGet("/pdf", DownloadAsync).WithName("DownloadPainterJobProtocol")
            .Produces<byte[]>(StatusCodes.Status200OK, "application/pdf").ProducesProblem(StatusCodes.Status404NotFound);

        painter.MapPost("/upload-url", CreateUploadAsync).WithName("CreateJobProtocolUpload")
            .WithValidation<ProtocolUploadRequest>().RequireRateLimiting(RateLimitPolicies.Uploads)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge).ProducesProblem(StatusCodes.Status415UnsupportedMediaType);
        painter.MapPost("/submit", SubmitAsync).WithName("SubmitJobProtocol").WithValidation<ProtocolSubmission>();
        admin.MapPost("/receive-in-person", ReceiveInPersonAsync).WithName("ReceiveJobProtocolInPerson");
    }

    private static async Task<Results<Ok<JobProtocolReceipt>, ProblemHttpResult>> GetAsync(
        Guid id, HttpContext http, JobsDbContext db, IPainterDirectory painters, IMediaService media, CancellationToken ct)
    {
        var protocol = await FindAsync(id, http, db, painters, lockForReceipt: false, ct);
        if (protocol is null)
        {
            return JobProblems.NotFound();
        }

        http.Response.Headers.CacheControl = "private, no-store";
        return TypedResults.Ok(await ReceiptAsync(protocol, await StatusAsync(id, db, ct), media, ct));
    }

    private static async Task<Results<Ok<ClientJobProtocol>, ProblemHttpResult>> ClientGetAsync(
        Guid id, HttpContext http, JobsDbContext db, IMediaService media, CancellationToken ct)
    {
        var userId = http.User.GetUserId()!.Value;
        var protocol = await db.Protocols.AsNoTracking()
            .SingleOrDefaultAsync(p => p.JobId == id && db.Jobs.Any(j => j.Id == id && j.ClientId == userId), ct);
        if (protocol is null)
        {
            return JobProblems.NotFound();
        }

        var files = await FilesAsync(protocol, media, ct);
        ClientProtocolSignature Signature(ProtocolStage stage) => new(
            StatusOf(protocol, stage), protocol.ReceivedAtFor(stage), [.. files.Where(f => protocol.FileIdsFor(stage).Contains(f.Id))]);
        http.Response.Headers.CacheControl = "private, no-store";
        return TypedResults.Ok(new ClientJobProtocol(Signature(ProtocolStage.Start), Signature(ProtocolStage.Delivery)));
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> DownloadAsync(
        Guid id, HttpContext http, JobsDbContext db, IPainterDirectory painters, CancellationToken ct)
    {
        var protocol = await FindAsync(id, http, db, painters, lockForReceipt: false, ct);
        if (protocol is null)
        {
            return JobProblems.NotFound();
        }

        http.Response.Headers.CacheControl = "private, no-store";
        return TypedResults.File(protocol.Pdf, "application/pdf", $"Pinta-{protocol.JobCode}.pdf");
    }

    private static async Task<Results<Ok<SignedUpload>, ProblemHttpResult>> CreateUploadAsync(
        Guid id, ProtocolUploadRequest request, [FromQuery] string? stage, HttpContext http, JobsDbContext db, IPainterDirectory painters, IMediaService media, CancellationToken ct)
    {
        var protocol = await FindAsync(id, http, db, painters, lockForReceipt: false, ct);
        if (protocol is null)
        {
            return JobProblems.NotFound();
        }
        if (ParseStage(stage) is not { } at)
        {
            return InvalidStage();
        }

        if (protocol.ReceivedAtFor(at) is not null)
        {
            return JobProblems.ConcurrencyConflict();
        }
        if (!ProtocolRules.CanReceive(at, await StatusAsync(id, db, ct)))
        {
            return JobProblems.InvalidTransition();
        }

        var (upload, refusal) = await media.CreateOwnedUploadAsync(new OwnedUploadRequest(
            MediaContext.SignedProtocol, http.User.GetUserId()!.Value, id, null, request.ContentType, request.SizeBytes), ct);
        return refusal switch
        {
            UploadRefusal.UnsupportedType => ApiProblem.Create(StatusCodes.Status415UnsupportedMediaType, ErrorCodes.UnsupportedMediaType),
            UploadRefusal.TooLarge => ApiProblem.Create(StatusCodes.Status413PayloadTooLarge, ErrorCodes.FileTooLarge),
            _ => TypedResults.Ok(upload!),
        };
    }

    private static Task<Results<Ok<JobProtocolReceipt>, ProblemHttpResult>> SubmitAsync(
        Guid id, ProtocolSubmission request, [FromQuery] string? stage, HttpContext http, JobsDbContext db, IPainterDirectory painters,
        IMediaService media, IUserDirectory users, TimeProvider clock, CancellationToken ct) =>
        ParseStage(stage) is { } at
            ? ReceiveAsync(id, at, [.. request.FileIds], http, db, painters, media, users, clock, ct)
            : Task.FromResult<Results<Ok<JobProtocolReceipt>, ProblemHttpResult>>(InvalidStage());

    private static Task<Results<Ok<JobProtocolReceipt>, ProblemHttpResult>> ReceiveInPersonAsync(
        Guid id, [FromQuery] string? stage, HttpContext http, JobsDbContext db, IPainterDirectory painters, IMediaService media,
        IUserDirectory users, TimeProvider clock, CancellationToken ct) =>
        ParseStage(stage) is { } at
            ? ReceiveAsync(id, at, [], http, db, painters, media, users, clock, ct)
            : Task.FromResult<Results<Ok<JobProtocolReceipt>, ProblemHttpResult>>(InvalidStage());

    private static async Task<Results<Ok<JobProtocolReceipt>, ProblemHttpResult>> ReceiveAsync(
        Guid id, ProtocolStage stage, Guid[] fileIds, HttpContext http, JobsDbContext db, IPainterDirectory painters, IMediaService media,
        IUserDirectory users, TimeProvider clock, CancellationToken ct)
    {
        // Serialize the two receipt channels before confirming files in the Media module.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var protocol = await FindAsync(id, http, db, painters, lockForReceipt: true, ct);
        if (protocol is null)
        {
            return JobProblems.NotFound();
        }

        http.Response.Headers.CacheControl = "private, no-store";
        var status = await StatusAsync(id, db, ct);
        if (protocol.ReceivedAtFor(stage) is not null)
        {
            if (!protocol.FileIdsFor(stage).ToHashSet().SetEquals(fileIds))
            {
                return JobProblems.ConcurrencyConflict();
            }

            return TypedResults.Ok(await ReceiptAsync(protocol, status, media, ct));
        }
        if (!ProtocolRules.CanReceive(stage, status))
        {
            return JobProblems.InvalidTransition();
        }

        var userId = http.User.GetUserId()!.Value;
        var user = await users.FindAsync(userId, ct);
        if (user is null)
        {
            return JobProblems.NotFound();
        }

        // SEC-03: a file is the evidence of one signature only.
        var other = stage == ProtocolStage.Start ? ProtocolStage.Delivery : ProtocolStage.Start;
        if (fileIds.Intersect(protocol.FileIdsFor(other)).Any())
        {
            return ApiProblem.Validation(new Dictionary<string, string[]> { ["fileIds"] = ["These files are already the other signature."] });
        }

        var files = fileIds.Length == 0
            ? []
            : await media.ConfirmOwnedAsync(fileIds, userId, id, null, MediaContext.SignedProtocol, ct);
        if (files.Count != fileIds.Length)
        {
            return ApiProblem.Create(StatusCodes.Status422UnprocessableEntity, ErrorCodes.ValidationFailed);
        }

        protocol.RecordReceipt(stage, userId, user.Name, clock.GetUtcNow(), fileIds);
        await db.SaveChangesAsync(ct);
        // Return PostgreSQL's stored timestamp so the original response and retries agree.
        await db.Entry(protocol).ReloadAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.Ok(await ReceiptAsync(protocol, status, media, ct));
    }

    private static async Task<JobProtocol?> FindAsync(
        Guid id, HttpContext http, JobsDbContext db, IPainterDirectory painters, bool lockForReceipt, CancellationToken ct)
    {
        Guid? painterId = null;
        if (!http.User.IsInRole(RoleNames.Admin))
        {
            var painter = await painters.FindByUserAsync(http.User.GetUserId()!.Value, ct);
            if (painter is null)
            {
                return null;
            }
            painterId = painter.Id;
        }

        if (lockForReceipt)
        {
            var rows = await db.Protocols.FromSql($"""
                SELECT *, xmin FROM jobs.job_protocols
                WHERE job_id = {id} AND ({painterId}::uuid IS NULL OR painter_id = {painterId}::uuid)
                FOR UPDATE
                """).ToListAsync(ct);
            return rows.SingleOrDefault();
        }

        return await db.Protocols.AsNoTracking().SingleOrDefaultAsync(
            p => p.JobId == id && (!painterId.HasValue || p.PainterId == painterId), ct);
    }

    /// <summary><c>start</c> or <c>delivery</c>; without a value, the delivery (as before P2.3).</summary>
    private static ProtocolStage? ParseStage(string? value) => value switch
    {
        null or "" or "delivery" => ProtocolStage.Delivery,
        "start" => ProtocolStage.Start,
        _ => null,
    };

    private static ProblemHttpResult InvalidStage() =>
        ApiProblem.Validation(new Dictionary<string, string[]> { ["stage"] = ["Use 'start' or 'delivery'."] });

    private static async Task<JobStatus> StatusAsync(Guid jobId, JobsDbContext db, CancellationToken ct) =>
        await db.Jobs.Where(j => j.Id == jobId).Select(j => j.Status).SingleAsync(ct);

    private static async Task<IReadOnlyList<StoredFile>> FilesAsync(JobProtocol protocol, IMediaService media, CancellationToken ct)
    {
        Guid[] ids = [.. protocol.StartFileIds, .. protocol.FileIds];
        return ids.Length == 0 ? [] : await media.FindAsync(ids, ct);
    }

    private static ProtocolStatus StatusOf(JobProtocol protocol, ProtocolStage stage) =>
        protocol.ReceivedAtFor(stage) is null ? ProtocolStatus.Pending
            : protocol.FileIdsFor(stage).Length == 0 ? ProtocolStatus.ReceivedInPerson : ProtocolStatus.Uploaded;

    private static async Task<JobProtocolReceipt> ReceiptAsync(JobProtocol protocol, JobStatus status, IMediaService media, CancellationToken ct)
    {
        var files = await FilesAsync(protocol, media, ct);
        ProtocolSignature Signature(ProtocolStage stage)
        {
            var state = StatusOf(protocol, stage);
            return new ProtocolSignature(state, protocol.ReceivedAtFor(stage), protocol.ReceivedByFor(stage),
                state == ProtocolStatus.Pending && ProtocolRules.CanReceive(stage, status), ProtocolRules.IsMissing(stage, status, protocol),
                [.. files.Where(f => protocol.FileIdsFor(stage).Contains(f.Id))]);
        }

        var delivery = Signature(ProtocolStage.Delivery);
        return new JobProtocolReceipt(
            delivery.Status, delivery.ReceivedAt, delivery.ReceivedBy, delivery.CanReceive, delivery.Missing, delivery.Files, Signature(ProtocolStage.Start));
    }
}
