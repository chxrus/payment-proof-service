using Microsoft.EntityFrameworkCore;
using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Domain.Entities;
using PaymentProofService.Api.Domain.Enums;

namespace PaymentProofService.Api.Infrastructure.Persistence.Repositories;

public sealed class SubmissionIntentRepository(PaymentProofDbContext dbContext) : ISubmissionIntentRepository
{
    public async Task RecoverInterruptedDispatchesAsync(DateTimeOffset recoveredAt, CancellationToken cancellationToken)
    {
        var interrupted = await dbContext.SubmissionIntents
            .Where(intent => intent.Status == SubmissionIntentStatus.Dispatching)
            .ToListAsync(cancellationToken);

        foreach (var intent in interrupted)
        {
            intent.ReturnToPending(recoveredAt);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<SubmissionIntent?> ClaimNextAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var intent = await dbContext.SubmissionIntents
            .FromSqlInterpolated($"""
                                  SELECT * FROM submission_intents
                                  WHERE status = {"PENDING"} AND next_attempt_at <= {now}
                                  ORDER BY next_attempt_at
                                  FOR UPDATE SKIP LOCKED
                                  LIMIT 1
                                  """)
            .Include(item => item.Operation)
            .SingleOrDefaultAsync(cancellationToken);

        if (intent is not null)
        {
            intent.StartAttempt(now);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return intent;
    }

    public async Task MarkSentAsync(Guid intentId, string providerPaymentId, DateTimeOffset completedAt,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var intent = await dbContext.SubmissionIntents
            .Include(item => item.Operation)
            .SingleOrDefaultAsync(item => item.Id == intentId, cancellationToken);

        if (intent is not null)
        {
            intent.Operation.SetProviderPaymentId(providerPaymentId, completedAt);
            intent.MarkSent(completedAt);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ScheduleRetryAsync(Guid intentId, DateTimeOffset nextAttemptAt, string error,
        CancellationToken cancellationToken)
    {
        var intent =
            await dbContext.SubmissionIntents.SingleOrDefaultAsync(item => item.Id == intentId, cancellationToken);
        if (intent is null)
        {
            return;
        }

        intent.ScheduleRetry(nextAttemptAt, error, nextAttemptAt);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}