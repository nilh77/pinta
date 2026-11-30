using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Jobs.Data;
using Pinta.Modules.Jobs.Features.Assignments;
using Pinta.Modules.Jobs.Features.Shared;
using Pinta.Modules.Painters.Contracts;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Http;
using JobReview = Pinta.Modules.Jobs.Domain.Review;

namespace Pinta.Modules.Jobs.Features.Reviews;

/// <summary>What the rating page shows before answering (C5.9): no job data beyond the painter's first name.</summary>
public sealed record PublicReview(string PainterFirstName, bool Submitted);

public sealed record SubmitReviewRequest(int Rating, string? Comment);

internal sealed class SubmitReviewRequestValidator : AbstractValidator<SubmitReviewRequest>
{
    public SubmitReviewRequestValidator()
    {
        RuleFor(r => r.Rating).InclusiveBetween(1, 5);
        RuleFor(r => r.Comment).MaximumLength(JobReview.MaxComment);
    }
}

/// <summary>A visible comment as clients see it: the reviewer's first name only.</summary>
public sealed record ReviewComment(int Rating, string Comment, string ClientFirstName, DateTimeOffset SubmittedAt);

/// <summary>The painter's rating as clients see it (C5.9). <see cref="Average"/> is null until the first rating.</summary>
public sealed record PainterRating(decimal? Average, int Count, IReadOnlyList<ReviewComment> Comments);

public sealed record AdminReview(
    Guid Id, Guid JobId, string JobCode, string ClientName, int Rating, string? Comment, DateTimeOffset SubmittedAt, bool CommentHidden);

public sealed record AdminPainterReviews(decimal? Average, int Count, IReadOnlyList<AdminReview> Items);

/// <summary>Ratings of painters by clients (C5.9, P2.4, A4.4).</summary>
internal static class ReviewEndpoints
{
    private const int CommentsShown = 5;

    public static void Map(IEndpointRouteBuilder app)
    {
        var open = app.MapGroup("/api/reviews/{token}").WithTags("Reviews").AllowAnonymous();
        open.MapGet("", GetAsync).WithName("GetReview").ProducesProblem(StatusCodes.Status404NotFound);
        open.MapPost("", SubmitAsync).WithName("SubmitReview").WithValidation<SubmitReviewRequest>()
            .RequireRateLimiting(RateLimitPolicies.PublicForm)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        var admin = app.MapGroup("/api/admin/painter-reviews").WithTags("Admin painters")
            .RequireAuthorization(policy => policy.RequireRole(RoleNames.Admin));
        admin.MapGet("", ListAsync).WithName("ListPainterReviews");
        admin.MapPost("/{id:guid}/hide", HideAsync).WithName("HideReviewComment").ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPost("/{id:guid}/show", ShowAsync).WithName("ShowReviewComment").ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>The client's link to rate (also the painter's to share) while the job is not rated yet.</summary>
    public static async Task<string?> PendingLinkAsync(JobsDbContext db, WebLinks links, Guid jobId, Locale locale, CancellationToken ct) =>
        await db.Reviews.AsNoTracking().Where(r => r.JobId == jobId && r.SubmittedAt == null).Select(r => r.Token).SingleOrDefaultAsync(ct) is { } token
            ? links.Review(token, locale)
            : null;

    /// <summary>Average over every rating (hidden comments included) and the latest visible comments (C5.9, A4.4).</summary>
    public static async Task<PainterRating> RatingAsync(JobsDbContext db, IUserDirectory users, Guid painterId, CancellationToken ct)
    {
        var rated = db.Reviews.AsNoTracking().Where(r => r.PainterId == painterId && r.SubmittedAt != null);
        var count = await rated.CountAsync(ct);
        if (count == 0)
        {
            return new PainterRating(null, 0, []);
        }

        var average = Math.Round((decimal)await rated.AverageAsync(r => r.Rating!.Value, ct), 1, MidpointRounding.AwayFromZero);
        var latest = await rated.Where(r => r.Comment != null && r.CommentHiddenAt == null)
            .OrderByDescending(r => r.SubmittedAt).Take(CommentsShown).ToListAsync(ct);
        var clients = (await users.FindManyAsync([.. latest.Select(r => r.ClientId).Distinct()], ct)).ToDictionary(u => u.Id, u => u.Name);
        return new PainterRating(average, count, [.. latest.Select(r => new ReviewComment(
            r.Rating!.Value, r.Comment!, AssignmentEndpoints.FirstName(clients.GetValueOrDefault(r.ClientId) ?? ""), r.SubmittedAt!.Value))]);
    }

    private static async Task<Results<Ok<PublicReview>, ProblemHttpResult>> GetAsync(
        string token, JobsDbContext db, IPainterDirectory painters, HttpContext http, CancellationToken ct)
    {
        var review = await db.Reviews.AsNoTracking().SingleOrDefaultAsync(r => r.Token == token, ct);
        if (review is null)
        {
            return JobProblems.NotFound();
        }

        http.Response.Headers.CacheControl = "private, no-store";
        var painter = await painters.FindAsync(review.PainterId, ct);
        return TypedResults.Ok(new PublicReview(AssignmentEndpoints.FirstName(painter?.Name ?? ""), review.IsSubmitted));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> SubmitAsync(
        string token, SubmitReviewRequest request, JobsDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var review = await db.Reviews.SingleOrDefaultAsync(r => r.Token == token, ct);
        if (review is null)
        {
            return JobProblems.NotFound();
        }

        if (review.IsSubmitted)
        {
            return JobProblems.ConcurrencyConflict();
        }

        review.Submit(request.Rating, request.Comment, clock.GetUtcNow());
        // Only an unanswered row is updated, so two submissions at once cannot both count.
        var saved = await db.Reviews.Where(r => r.Id == review.Id && r.SubmittedAt == null).ExecuteUpdateAsync(set => set
            .SetProperty(r => r.Rating, review.Rating)
            .SetProperty(r => r.Comment, review.Comment)
            .SetProperty(r => r.SubmittedAt, review.SubmittedAt), ct);
        if (saved == 0)
        {
            return JobProblems.ConcurrencyConflict();
        }

        // The update ran outside the change tracker; this save only raises the notices of the submission.
        db.Entry(review).Property(r => r.SubmittedAt).IsModified = true;
        db.Entry(review).Property(r => r.Rating).IsModified = true;
        db.Entry(review).Property(r => r.Comment).IsModified = true;
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Ok<AdminPainterReviews>> ListAsync(
        [FromQuery] Guid painterId, JobsDbContext db, IUserDirectory users, CancellationToken ct)
    {
        var reviews = await db.Reviews.AsNoTracking().Where(r => r.PainterId == painterId && r.SubmittedAt != null)
            .OrderByDescending(r => r.SubmittedAt).ToListAsync(ct);
        var jobIds = reviews.Select(r => r.JobId).ToList();
        var codes = await db.Jobs.AsNoTracking().Where(j => jobIds.Contains(j.Id)).ToDictionaryAsync(j => j.Id, j => j.Code, ct);
        var clients = (await users.FindManyAsync([.. reviews.Select(r => r.ClientId).Distinct()], ct)).ToDictionary(u => u.Id, u => u.Name);
        var average = reviews.Count == 0
            ? (decimal?)null
            : Math.Round((decimal)reviews.Average(r => r.Rating!.Value), 1, MidpointRounding.AwayFromZero);
        return TypedResults.Ok(new AdminPainterReviews(average, reviews.Count, [.. reviews.Select(r => new AdminReview(
            r.Id, r.JobId, codes.GetValueOrDefault(r.JobId) ?? "", clients.GetValueOrDefault(r.ClientId) ?? "", r.Rating!.Value, r.Comment,
            r.SubmittedAt!.Value, r.CommentHiddenAt is not null))]));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> HideAsync(
        Guid id, JobsDbContext db, TimeProvider clock, HttpContext http, CancellationToken ct)
    {
        var review = await db.Reviews.SingleOrDefaultAsync(r => r.Id == id && r.SubmittedAt != null, ct);
        if (review is null)
        {
            return JobProblems.NotFound();
        }

        if (review.CommentHiddenAt is null)
        {
            review.HideComment(http.User.GetUserId()!.Value, clock.GetUtcNow());
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ShowAsync(Guid id, JobsDbContext db, CancellationToken ct)
    {
        var review = await db.Reviews.SingleOrDefaultAsync(r => r.Id == id && r.SubmittedAt != null, ct);
        if (review is null)
        {
            return JobProblems.NotFound();
        }

        review.ShowComment();
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
