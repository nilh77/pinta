using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Identity.Domain;
using Pinta.Modules.Identity.Features.Me;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Http;
using QRCoder;

namespace Pinta.Modules.Identity.Features.Security;

/// <summary>The code from the authenticator app (6 digits) or one recovery code.</summary>
public sealed record TwoFactorCodeRequest(string Code);

/// <summary>The password or, with two-step verification on, a code from the app or a recovery code.</summary>
public sealed record ReauthenticateRequest(string? Password, string? Code);

public sealed record TwoFactorStatus(bool Enabled, int RecoveryCodesLeft);

/// <summary>A new authenticator key: the QR (SVG) and the key in groups of 4 to type it by hand.</summary>
public sealed record TwoFactorSetup(string SharedKey, string AuthenticatorUri, string QrCodeSvg);

/// <summary>Shown once: each one replaces the app's code a single time.</summary>
public sealed record RecoveryCodes(IReadOnlyList<string> Codes);

internal sealed class TwoFactorCodeRequestValidator : AbstractValidator<TwoFactorCodeRequest>
{
    public TwoFactorCodeRequestValidator() => RuleFor(r => r.Code).NotEmpty().MaximumLength(32);
}

internal sealed class ReauthenticateRequestValidator : AbstractValidator<ReauthenticateRequest>
{
    public ReauthenticateRequestValidator()
    {
        RuleFor(r => r.Password).NotEmpty().When(r => string.IsNullOrWhiteSpace(r.Code)).WithMessage("Give the password or a code.");
        RuleFor(r => r.Code).MaximumLength(32);
    }
}

/// <summary>
/// SEC-08: the second login step, re-authentication for sensitive operations and the admins' two-step verification
/// (TOTP with any authenticator app, 10 recovery codes). Setup is open to an admin without 2FA: it does not use the admin
/// role requirement, which <see cref="AdminTwoFactorHandler"/> closes until it is on.
/// </summary>
internal static class TwoFactorEndpoints
{
    private const int RecoveryCodeCount = 10;
    private const string Issuer = "Pinta";

    public static void Map(RouteGroupBuilder auth)
    {
        auth.MapPost("/login/2fa", LoginAsync)
            .WithValidation<TwoFactorCodeRequest>()
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .WithName("LoginTwoFactor")
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        auth.MapPost("/reauthenticate", ReauthenticateAsync)
            .RequireAuthorization()
            .WithValidation<ReauthenticateRequest>()
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .WithName("Reauthenticate");

        var twoFactor = auth.MapGroup("/2fa")
            .RequireAuthorization(policy => policy.RequireAssertion(context => context.User.IsInRole(RoleNames.Admin)));
        twoFactor.MapGet("", StatusAsync).WithName("GetTwoFactor");
        twoFactor.MapPost("/setup", SetupAsync).RequireRecentAuthentication().WithName("SetupTwoFactor")
            .ProducesProblem(StatusCodes.Status409Conflict);
        twoFactor.MapPost("/enable", EnableAsync).RequireRecentAuthentication().WithValidation<TwoFactorCodeRequest>().WithName("EnableTwoFactor")
            .ProducesProblem(StatusCodes.Status409Conflict);
        twoFactor.MapPost("/recovery-codes", RegenerateAsync).RequireRecentAuthentication().WithName("RegenerateRecoveryCodes")
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<MeResponse>, ProblemHttpResult>> LoginAsync(
        TwoFactorCodeRequest request, UserManager<User> users, SignInManager<User> signIn)
    {
        var user = await signIn.GetTwoFactorAuthenticationUserAsync();
        if (user is null || user.IsDisabled)
        {
            return ApiProblem.Create(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated);
        }

        // Wrong codes count towards the lockout like wrong passwords (Identity does it in both methods).
        var result = AuthenticatorCode(request.Code) is { } totp
            ? await signIn.TwoFactorAuthenticatorSignInAsync(totp, isPersistent: true, rememberClient: false)
            : await signIn.TwoFactorRecoveryCodeSignInAsync(RecoveryCode(request.Code));
        return result.Succeeded
            ? TypedResults.Ok(await MeResponse.ForAsync(user, users))
            : ApiProblem.Create(StatusCodes.Status401Unauthorized, ErrorCodes.InvalidTwoFactorCode);
    }

    /// <summary>Marks the session as confirmed now; the operations behind <see cref="RecentAuthentication"/> allow 10 minutes.</summary>
    private static async Task<Results<NoContent, ProblemHttpResult>> ReauthenticateAsync(
        ReauthenticateRequest request, HttpContext http, UserManager<User> users, SignInManager<User> signIn, TimeProvider clock)
    {
        var user = await users.GetUserAsync(http.User);
        if (user is null)
        {
            return ApiProblem.Create(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated);
        }

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            if (!(await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true)).Succeeded)
            {
                return ApiProblem.Validation(new Dictionary<string, string[]> { ["password"] = ["The password is not correct."] });
            }
        }
        else if (!await VerifyCodeAsync(users, user, request.Code!))
        {
            return ApiProblem.Validation(new Dictionary<string, string[]> { ["code"] = ["The code is not correct."] });
        }

        var session = await http.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        if (!session.Succeeded)
        {
            return ApiProblem.Create(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated);
        }

        session.Properties.Items[RecentAuthentication.AuthenticatedAtKey] = RecentAuthentication.Format(clock.GetUtcNow());
        await http.SignInAsync(IdentityConstants.ApplicationScheme, session.Principal, session.Properties);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<TwoFactorStatus>, ProblemHttpResult>> StatusAsync(HttpContext http, UserManager<User> users)
    {
        var user = await users.GetUserAsync(http.User);
        if (user is null)
        {
            return ApiProblem.Create(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated);
        }

        var enabled = await users.GetTwoFactorEnabledAsync(user);
        return TypedResults.Ok(new TwoFactorStatus(enabled, enabled ? await users.CountRecoveryCodesAsync(user) : 0));
    }

    /// <summary>A fresh key each time, so a key seen before and never confirmed stops working.</summary>
    private static async Task<Results<Ok<TwoFactorSetup>, ProblemHttpResult>> SetupAsync(
        HttpContext http, UserManager<User> users, SignInManager<User> signIn)
    {
        var user = await users.GetUserAsync(http.User);
        if (user is null)
        {
            return ApiProblem.Create(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated);
        }

        if (await users.GetTwoFactorEnabledAsync(user))
        {
            return ApiProblem.Create(StatusCodes.Status409Conflict, ErrorCodes.InvalidTransition);
        }

        await users.ResetAuthenticatorKeyAsync(user);
        // The key reset changes the security stamp: keep this session.
        await signIn.RefreshSignInAsync(user);
        var key = (await users.GetAuthenticatorKeyAsync(user))!;
        var uri = $"otpauth://totp/{Uri.EscapeDataString(Issuer)}:{Uri.EscapeDataString(user.Email!)}" +
                  $"?secret={key}&issuer={Uri.EscapeDataString(Issuer)}&digits=6";
        return TypedResults.Ok(new TwoFactorSetup(Grouped(key), uri, QrSvg(uri)));
    }

    private static async Task<Results<Ok<RecoveryCodes>, ProblemHttpResult>> EnableAsync(
        TwoFactorCodeRequest request, HttpContext http, UserManager<User> users, SignInManager<User> signIn)
    {
        var user = await users.GetUserAsync(http.User);
        if (user is null)
        {
            return ApiProblem.Create(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated);
        }

        if (await users.GetTwoFactorEnabledAsync(user))
        {
            return ApiProblem.Create(StatusCodes.Status409Conflict, ErrorCodes.InvalidTransition);
        }

        var code = AuthenticatorCode(request.Code);
        if (code is null || await users.GetAuthenticatorKeyAsync(user) is null
            || !await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
        {
            return ApiProblem.Validation(new Dictionary<string, string[]> { ["code"] = ["The code is not correct."] });
        }

        await users.SetTwoFactorEnabledAsync(user, true);
        var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount);
        // New stamp and the two-factor claim: this session goes on into the admin area.
        await signIn.RefreshSignInAsync(user);
        return TypedResults.Ok(new RecoveryCodes([.. codes!]));
    }

    private static async Task<Results<Ok<RecoveryCodes>, ProblemHttpResult>> RegenerateAsync(
        HttpContext http, UserManager<User> users, SignInManager<User> signIn)
    {
        var user = await users.GetUserAsync(http.User);
        if (user is null)
        {
            return ApiProblem.Create(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated);
        }

        if (!await users.GetTwoFactorEnabledAsync(user))
        {
            return ApiProblem.Create(StatusCodes.Status409Conflict, ErrorCodes.InvalidTransition);
        }

        var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount);
        await signIn.RefreshSignInAsync(user);
        return TypedResults.Ok(new RecoveryCodes([.. codes!]));
    }

    private static async Task<bool> VerifyCodeAsync(UserManager<User> users, User user, string code)
    {
        if (await users.IsLockedOutAsync(user) || !await users.GetTwoFactorEnabledAsync(user))
        {
            return false;
        }

        var valid = AuthenticatorCode(code) is { } totp
            ? await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, totp)
            : (await users.RedeemTwoFactorRecoveryCodeAsync(user, RecoveryCode(code))).Succeeded;
        if (!valid)
        {
            await users.AccessFailedAsync(user);
        }

        return valid;
    }

    /// <summary>Six digits, with the spaces or dash some apps show; anything else is taken as a recovery code.</summary>
    private static string? AuthenticatorCode(string code)
    {
        var digits = code.Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);
        return digits.Length == 6 && digits.All(char.IsAsciiDigit) ? digits : null;
    }

    private static string RecoveryCode(string code) => code.Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant();

    private static string Grouped(string key) =>
        string.Join(' ', key.ToLowerInvariant().Chunk(4).Select(chunk => new string(chunk)));

    private static string QrSvg(string uri)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(uri, QRCodeGenerator.ECCLevel.M);
        return new SvgQRCode(data).GetGraphic(4);
    }
}
