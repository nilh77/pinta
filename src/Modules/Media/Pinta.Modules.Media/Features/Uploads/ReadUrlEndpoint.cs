using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Jobs.Contracts;
using Pinta.Modules.Media.Contracts;
using Pinta.Modules.Media.Data;
using Pinta.Modules.Media.Storage;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Http;

namespace Pinta.Modules.Media.Features.Uploads;

public sealed record ReadUrlResponse(string Url, DateTimeOffset ExpiresAt);

/// <summary>GET /api/media/{fileId}/url — signed read URL for admins and, for what their screen shows, the job's client; anyone else gets 404 (C5.5, SEC-04).</summary>
internal static class ReadUrlEndpoint
{
    public static void Map(RouteGroupBuilder media) =>
        media.MapGet("/{fileId:guid}/url", HandleAsync)
            .RequireAuthorization()
            .WithName("GetMediaUrl")
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<Results<Ok<ReadUrlResponse>, ProblemHttpResult>> HandleAsync(
        Guid fileId, ClaimsPrincipal user, MediaDbContext db, ObjectStorage storage, IJobAccess jobs, IAdminAccess admins, CancellationToken cancellationToken)
    {
        var file = await db.Files.AsNoTracking().SingleOrDefaultAsync(f => f.Id == fileId && f.Confirmed, cancellationToken);
        var userId = user.GetUserId();
        if (file is null || file.Context == MediaContext.SignedProtocol || userId is null || !await MayReadAsync(user, userId.Value, file.JobId, file.Context, jobs, admins, cancellationToken))
        {
            return ApiProblem.Create(StatusCodes.Status404NotFound, ErrorCodes.NotFound);
        }

        var (url, expiresAt) = storage.CreateDownload(file.StorageKey, MediaService.ReadUrlLifetime);
        return TypedResults.Ok(new ReadUrlResponse(url, expiresAt));
    }

    /// <summary>
    /// SEC-04: who may read which file here. Admins (with two-step verification on, SEC-08): any file except signed protocols (those go through the protocol
    /// endpoints). The job's client: only what their job screen shows them, i.e. their own photos and the painter's
    /// progress and result photos; never incidents, site visits, painter documents or support screenshots.
    /// </summary>
    public static readonly MediaContext[] ClientReadable = [MediaContext.Element, MediaContext.JobGeneral, MediaContext.Progress, MediaContext.Result];

    private static async Task<bool> MayReadAsync(
        ClaimsPrincipal user, Guid userId, Guid? jobId, MediaContext context, IJobAccess jobs, IAdminAccess admins, CancellationToken cancellationToken) =>
        admins.Allows(user)
        || (ClientReadable.Contains(context) && jobId is { } id && await jobs.IsClientOfAsync(id, userId, cancellationToken));
}
