using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pinta.Modules.Jobs.Contracts;
using Pinta.Modules.Jobs.Data;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Jobs.Domain;
using Pinta.Modules.Notifications.Contracts;
using Pinta.Modules.Painters.Contracts;
using Pinta.Modules.Payments.Contracts;
using Pinta.Modules.Quoting.Contracts;
using Pinta.SharedKernel;
using Pinta.SharedKernel.Events;
using Pinta.SharedKernel.Http;

namespace Pinta.Modules.Jobs.Features.Payments;

internal sealed class PayableJobs(JobsDbContext db, IQuoteVersions quotes) : IPayableJobs
{
    public async Task<PayableJob?> FindAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await db.Jobs.AsNoTracking().SingleOrDefaultAsync(j => j.Id == jobId, cancellationToken);
        if (job is null)
        {
            return null;
        }

        // Amounts only once a price is confirmed; before that the current version is the client's estimate.
        var quote = job.QuoteValidUntil is null ? null : await quotes.GetClientAsync(job.CurrentQuoteVersionId, "pt", cancellationToken);
        return new PayableJob(
            job.Id, job.Code, job.ClientId, job.Status, job.QuoteValidUntil, quote?.TotalCents, quote?.DepositCents, quote?.BalanceCents,
            Money.ToCents(job.SiteVisitPrice ?? 0), job.TaxId, job.CompanyName, job.AddressLine1, job.PostalCode, job.Locality);
    }
}

/// <summary>
/// A payment confirmed by Stripe moves the job (docs/states.md, actor "Sistema"): the deposit takes the confirmed price to
/// "Señal pagada", the balance takes a finished job to "Cerrado" (and the painter's payout is due). A site visit payment
/// changes no state.
/// </summary>
internal sealed class MoveJobWhenPaid(
    JobsDbContext db, IEventPublisher events, TimeProvider clock, IEmailQueue emails, IUserDirectory users, IPainterDirectory painters,
    WebLinks links, ILogger<MoveJobWhenPaid> logger)
    : IIntegrationEventHandler<PaymentSucceeded>
{
    public async Task HandleAsync(PaymentSucceeded paid, CancellationToken cancellationToken)
    {
        var to = paid.Type switch
        {
            PaymentType.Deposit => JobStatus.DepositPaid,
            PaymentType.Balance => JobStatus.Closed,
            _ => (JobStatus?)null,
        };
        var job = to is null ? null : await db.Jobs.SingleOrDefaultAsync(j => j.Id == paid.JobId, cancellationToken);
        if (job is null || job.Status == to)
        {
            return;
        }

        if (!JobStateMachine.IsAllowed(job.Status, to!.Value, JobActor.System))
        {
            logger.LogWarning("Payment {PaymentId} arrived for job {JobId} in {Status}; no transition", paid.PaymentId, job.Id, job.Status);
            return;
        }

        var now = clock.GetUtcNow();
        job.TransitionTo(to.Value, JobActor.System, null, null, now);
        var assignment = to == JobStatus.Closed
            ? await db.Assignments.AsNoTracking()
                .Where(a => a.JobId == job.Id && (a.Status == AssignmentStatus.Completed || a.Status == AssignmentStatus.Accepted))
                .OrderByDescending(a => a.OfferedAt).FirstOrDefaultAsync(cancellationToken)
            : null;
        // C5.9: closing with a painter opens the client's one-time rating link, saved with the transition.
        var review = assignment is null || await db.Reviews.AnyAsync(r => r.JobId == job.Id, cancellationToken)
            ? null
            : new Domain.Review { JobId = job.Id, PainterId = assignment.PainterId, ClientId = job.ClientId, CreatedAt = now };
        if (review is not null)
        {
            db.Reviews.Add(review);
        }

        await db.SaveChangesAsync(cancellationToken);
        if (to == JobStatus.Closed)
        {
            await events.PublishAsync(
                new JobClosed(job.Id, job.Code, assignment?.PainterId, assignment is null ? 0 : Money.ToCents(assignment.PainterPay)), cancellationToken);
        }

        if (review is not null && await users.FindAsync(job.ClientId, cancellationToken) is { } client
            && await painters.FindAsync(review.PainterId, cancellationToken) is { } painter)
        {
            await emails.EnqueueAsync(new ReviewRequestedEmail(client.Email, client.Locale, client.Name, job.Code,
                Assignments.AssignmentEndpoints.FirstName(painter.Name), links.Review(review.Token, client.Locale)) { JobId = job.Id }, cancellationToken);
        }
    }
}
