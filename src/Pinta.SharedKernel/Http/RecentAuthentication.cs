using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;

namespace Pinta.SharedKernel.Http;

/// <summary>
/// SEC-08: sensitive admin operations need the password or a two-step code given in the last 10 minutes. The time lives in
/// the session cookie's properties (set on sign-in and by <c>POST /api/auth/reauthenticate</c>), which survive the security
/// stamp check and the cookie's renewal.
/// </summary>
public static class RecentAuthentication
{
    public const string AuthenticatedAtKey = "pinta.authenticated_at";

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    public static string Format(DateTimeOffset at) => at.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    public static DateTimeOffset? Parse(AuthenticationProperties? properties) =>
        properties?.Items.TryGetValue(AuthenticatedAtKey, out var value) == true
        && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var at)
            ? at
            : null;

    public static async Task<bool> IsRecentAsync(HttpContext http)
    {
        var result = await http.AuthenticateAsync();
        if (!result.Succeeded || Parse(result.Properties) is not { } at)
        {
            return false;
        }

        var now = http.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        return at <= now && now - at <= Window;
    }

    public static ProblemHttpResult Required() => ApiProblem.Create(StatusCodes.Status403Forbidden, ErrorCodes.ReauthenticationRequired);

    /// <summary>The endpoint answers 403 <c>reauthentication_required</c> without a recent confirmation.</summary>
    public static RouteHandlerBuilder RequireRecentAuthentication(this RouteHandlerBuilder builder) =>
        builder
            .AddEndpointFilter(async (context, next) => await IsRecentAsync(context.HttpContext) ? await next(context) : Required())
            .ProducesProblem(StatusCodes.Status403Forbidden);
}
