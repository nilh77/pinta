using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Identity.Domain;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Http;

namespace Pinta.Modules.Identity.Features.Security;

internal sealed class AdminAccess(bool twoFactorRequired) : IAdminAccess
{
    public bool TwoFactorRequired => twoFactorRequired;

    public bool Allows(ClaimsPrincipal user) =>
        user.IsInRole(RoleNames.Admin) && (!twoFactorRequired || user.HasClaim(SecurityClaims.TwoFactorEnabled, "true"));
}

/// <summary>Adds <see cref="SecurityClaims.TwoFactorEnabled"/>; it is rebuilt on every sign-in and security stamp check.</summary>
internal sealed class PintaClaimsPrincipalFactory(
    UserManager<User> users, RoleManager<IdentityRole<Guid>> roles, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<User, IdentityRole<Guid>>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        if (await UserManager.GetTwoFactorEnabledAsync(user))
        {
            identity.AddClaim(new Claim(SecurityClaims.TwoFactorEnabled, "true"));
        }

        return identity;
    }
}

/// <summary>
/// Fails every requirement of the admin role for an admin without two-step verification, so the whole admin area answers
/// 403 <c>two_factor_setup_required</c> (<see cref="AuthorizationResultHandler"/>). The 2FA setup endpoints do not use the
/// role requirement.
/// </summary>
internal sealed class AdminTwoFactorHandler(IAdminAccess access) : IAuthorizationHandler
{
    public Task HandleAsync(AuthorizationHandlerContext context)
    {
        var asksForAdmin = context.Requirements.OfType<RolesAuthorizationRequirement>().Any(r => r.AllowedRoles.Contains(RoleNames.Admin));
        if (asksForAdmin && context.User.IsInRole(RoleNames.Admin) && !access.Allows(context.User))
        {
            context.Fail(new AuthorizationFailureReason(this, ErrorCodes.TwoFactorSetupRequired));
        }

        return Task.CompletedTask;
    }
}

/// <summary>Gives the 403 of a missing two-step verification its own code; everything else as by default.</summary>
internal sealed class AuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden && authorizeResult.AuthorizationFailure?.FailureReasons.Any(r => r.Handler is AdminTwoFactorHandler) == true)
        {
            await ApiProblem.Create(StatusCodes.Status403Forbidden, ErrorCodes.TwoFactorSetupRequired).ExecuteAsync(context);
            return;
        }

        await _default.HandleAsync(next, context, policy, authorizeResult);
    }
}

/// <summary>
/// SEC-08: the session cookie remembers when the user last proved who they are (<see cref="RecentAuthentication"/>) and,
/// for admins, when the session started: an admin session ends 12 hours after the login however much it is used, while
/// clients and painters keep the 14-day sliding session.
/// </summary>
internal static class SessionEvents
{
    public const string StartedAtKey = "pinta.session_started_at";

    public static readonly TimeSpan AdminLifetime = TimeSpan.FromHours(12);

    /// <summary>Stamps a new sign-in; a refresh (same properties) keeps the original times.</summary>
    public static Task SigningInAsync(CookieSigningInContext context)
    {
        var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        var items = context.Properties.Items;
        if (!items.ContainsKey(RecentAuthentication.AuthenticatedAtKey))
        {
            items[RecentAuthentication.AuthenticatedAtKey] = RecentAuthentication.Format(now);
        }

        if (context.Principal?.IsInRole(RoleNames.Admin) == true)
        {
            var started = StartedAt(context.Properties);
            if (started is null)
            {
                started = now;
                items[StartedAtKey] = RecentAuthentication.Format(now);
            }

            context.Properties.IsPersistent = true;
            context.Properties.ExpiresUtc = started + AdminLifetime;
        }

        return Task.CompletedTask;
    }

    /// <summary>An admin session past its 12 hours (or from before this rule) is rejected before the stamp check.</summary>
    public static Func<CookieValidatePrincipalContext, Task> ValidatePrincipal(Func<CookieValidatePrincipalContext, Task> identityCheck) =>
        async context =>
        {
            if (context.Principal?.IsInRole(RoleNames.Admin) == true)
            {
                var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
                if (StartedAt(context.Properties) is not { } started || now >= started + AdminLifetime)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                    return;
                }
            }

            await identityCheck(context);
        };

    private static DateTimeOffset? StartedAt(AuthenticationProperties properties) =>
        properties.Items.TryGetValue(StartedAtKey, out var value)
        && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var at)
            ? at
            : null;
}
