using System.Security.Claims;

namespace Pinta.Modules.Identity.Contracts;

/// <summary>Claims Pinta adds to the session besides Identity's own.</summary>
public static class SecurityClaims
{
    /// <summary>Present (<c>true</c>) when the account has two-step verification on (SEC-08).</summary>
    public const string TwoFactorEnabled = "pinta:two_factor";
}

/// <summary>
/// SEC-08: an admin reaches the admin area (API and <c>/hangfire</c>) only with two-step verification on. Without it the
/// admin can sign in and set it up, nothing else.
/// </summary>
public interface IAdminAccess
{
    /// <summary>Whether two-step verification is mandatory for admins (always outside the tests).</summary>
    bool TwoFactorRequired { get; }

    /// <summary>An admin who may use the admin area now.</summary>
    bool Allows(ClaimsPrincipal user);
}
