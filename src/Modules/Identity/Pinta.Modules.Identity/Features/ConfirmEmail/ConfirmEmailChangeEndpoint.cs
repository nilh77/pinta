using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Identity.Domain;
using Pinta.Modules.Notifications.Contracts;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Events;
using Pinta.SharedKernel.Http;

namespace Pinta.Modules.Identity.Features.ConfirmEmail;

public sealed record ConfirmEmailChangeRequest(Guid UserId, string Token);

internal sealed class ConfirmEmailChangeRequestValidator : AbstractValidator<ConfirmEmailChangeRequest>
{
    public ConfirmEmailChangeRequestValidator()
    {
        RuleFor(r => r.UserId).NotEmpty();
        RuleFor(r => r.Token).NotEmpty();
    }
}

/// <summary>
/// SEC-08 (C5.8): the link to a new email goes to that address and the current one is told; the account keeps its email
/// until the link is opened. The token is bound to the new address and to the security stamp, so a newer change or a
/// password change voids it. The email is not in the link.
/// </summary>
internal sealed class EmailChangeSender(UserManager<User> users, IEmailQueue emails, IConfiguration configuration)
{
    public async Task SendAsync(User user, string newEmail, CancellationToken cancellationToken)
    {
        var token = await users.GenerateChangeEmailTokenAsync(user, newEmail);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var webUrl = (configuration["Web:BaseUrl"] ?? "http://localhost:3000").TrimEnd('/');
        var url = $"{webUrl}/{user.Locale.ToString().ToLowerInvariant()}/confirmar-cambio-email?userId={user.Id}&token={encodedToken}";
        await emails.EnqueueAsync(new EmailChangeEmail(newEmail, user.Locale, user.Name, url), cancellationToken);
        await emails.EnqueueAsync(new EmailChangeRequestedEmail(user.Email!, user.Locale, user.Name, newEmail), cancellationToken);
    }
}

/// <summary>POST /api/auth/confirm-email-change — the pending new email becomes the account's, confirmed; other sessions end.</summary>
internal static class ConfirmEmailChangeEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/confirm-email-change", HandleAsync)
            .WithValidation<ConfirmEmailChangeRequest>()
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .WithName("ConfirmEmailChange")
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        ConfirmEmailChangeRequest request, UserManager<User> users, SignInManager<User> signIn, IEventPublisher events,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(request.UserId.ToString());
        var token = ConfirmationEmailSender.DecodeToken(request.Token);
        if (user?.NewEmail is not { } newEmail || token is null || user.IsDisabled)
        {
            return InvalidLink();
        }

        if (await users.FindByEmailAsync(newEmail) is { } other && other.Id != user.Id)
        {
            return ApiProblem.Create(StatusCodes.Status409Conflict, ErrorCodes.EmailTaken);
        }

        var wasConfirmed = user.EmailConfirmed;
        // ChangeEmailAsync checks the token, confirms the address, renews the security stamp and saves the rest with it.
        user.UserName = newEmail;
        user.NewEmail = null;
        if (!(await users.ChangeEmailAsync(user, newEmail, token)).Succeeded)
        {
            return InvalidLink();
        }

        // This browser keeps (or gets nothing new for) its session; the stamp change ends the others within a minute.
        if (signIn.Context.User.Identity?.IsAuthenticated == true && users.GetUserId(signIn.Context.User) == user.Id.ToString())
        {
            await signIn.RefreshSignInAsync(user);
        }

        if (!wasConfirmed)
        {
            await events.PublishAsync(new EmailConfirmed(user.Id), cancellationToken);
        }

        return TypedResults.NoContent();
    }

    private static ProblemHttpResult InvalidLink() =>
        ApiProblem.Validation(new Dictionary<string, string[]> { ["token"] = ["The link is invalid or has expired."] });
}
