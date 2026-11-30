using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Pinta.Modules.Payments.Data;
using Pinta.Modules.Payments.Domain;
using Pinta.Modules.Payments.Stripe;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Http;
using Stripe;

namespace Pinta.Modules.Payments.Features.Webhooks;

/// <summary>
/// POST /api/webhooks/stripe (S4): the signature is checked against <c>Stripe:WebhookSecret</c> (400 if it fails) and
/// the event id is stored before anything else, so a repeated event answers 200 without repeating its effects. A
/// failure rolls everything back and answers 500, and Stripe retries.
/// </summary>
internal static class StripeWebhookEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/webhooks/stripe", HandleAsync)
            .WithTags("Payments")
            .AllowAnonymous()
            // SEC-09: Stripe's events are a few kilobytes; anything larger is not Stripe.
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxBodyBytes))
            .ExcludeFromDescription();

    public const long MaxBodyBytes = 256 * 1024;

    private static async Task<Results<Ok, ProblemHttpResult>> HandleAsync(
        HttpRequest request, StripeOptions options, PaymentsDbContext db, WebhookProcessor processor, TimeProvider clock,
        ILogger<WebhookProcessor> logger, CancellationToken cancellationToken)
    {
        // Stripe.net throws NullReferenceException, not StripeException, when the header is missing. Checked before
        // reading the body, so an unsigned request costs nothing (SEC-09).
        string? signature = request.Headers["Stripe-Signature"];
        if (string.IsNullOrEmpty(signature) || request.ContentLength > MaxBodyBytes)
        {
            logger.LogWarning("Rejected a Stripe webhook: no signature or too large");
            return ApiProblem.Create(StatusCodes.Status400BadRequest, ErrorCodes.BadRequest);
        }

        using var reader = new StreamReader(request.Body);
        var json = await reader.ReadToEndAsync(cancellationToken);

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(json, signature, options.WebhookSecret ?? "", throwOnApiVersionMismatch: false);
        }
        catch (StripeException e)
        {
            logger.LogWarning("Rejected a Stripe webhook: {Reason}", e.Message);
            return ApiProblem.Create(StatusCodes.Status400BadRequest, ErrorCodes.BadRequest);
        }

        // SEC-09: a live key takes only live events and a test key only test events.
        var liveKey = options.SecretKey?.StartsWith("sk_live_", StringComparison.Ordinal) == true;
        var testKey = options.SecretKey?.StartsWith("sk_test_", StringComparison.Ordinal) == true;
        if ((liveKey && !stripeEvent.Livemode) || (testKey && stripeEvent.Livemode))
        {
            logger.LogWarning("Rejected a Stripe webhook {EventId}: wrong mode", stripeEvent.Id);
            return ApiProblem.Create(StatusCodes.Status400BadRequest, ErrorCodes.BadRequest);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.StripeEvents.Add(new StripeEvent { Id = stripeEvent.Id, Type = stripeEvent.Type, Payload = json, ProcessedAt = clock.GetUtcNow() });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            logger.LogInformation("Stripe event {EventId} already processed", stripeEvent.Id);
            return TypedResults.Ok();
        }

        await processor.ProcessAsync(stripeEvent, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return TypedResults.Ok();
    }
}
