using Microsoft.EntityFrameworkCore;
using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Domain.Entities;
using PaymentProofService.Api.Domain.Enums;

namespace PaymentProofService.Api.Infrastructure.Persistence.Repositories;

public sealed class SubmissionIntentRepository(PaymentProofDbContext dbContext) : ISubmissionIntentRepository
{
    public async Task RecoverInterruptedDispatchesAsync(DateTimeOffset recoveredAt, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var interrupted = await dbContext.SubmissionIntents
            .FromSqlInterpolated($"""
                                  SELECT submission_intents.*
                                  FROM submission_intents
                                  INNER JOIN operations ON operations.operation_id = submission_intents.operation_id
                                  WHERE submission_intents.status = {"DISPATCHING"}
                                     OR (submission_intents.status = {"SENT"} AND operations.status = {"PROCESSING"})
                                  FOR UPDATE OF submission_intents
                                  """)
            .ToListAsync(cancellationToken);

        foreach (var intent in interrupted)
        {
            intent.ReturnToPending(recoveredAt);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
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
        var operationId = await dbContext.SubmissionIntents
            .AsNoTracking()
            .Where(item => item.Id == intentId)
            .Select(item => item.OperationId)
            .SingleOrDefaultAsync(cancellationToken);

        if (operationId is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var operation = await dbContext.Operations
            .FromSqlInterpolated(
                $"SELECT * FROM operations WHERE operation_id = {operationId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        var intent = await dbContext.SubmissionIntents
            .FromSqlInterpolated(
                $"SELECT * FROM submission_intents WHERE id = {intentId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

        if (intent is not null && operation is not null)
        {
            // A callback may have committed before the provider's HTTP response.
            // Its payment ID is authoritative, so never overwrite it with a late response.
            if (operation.ProviderPaymentId is null)
            {
                operation.SetProviderPaymentId(providerPaymentId, completedAt);
            }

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

    public Task<int> CountUnfinishedAsync(CancellationToken cancellationToken) =>
        dbContext.SubmissionIntents.CountAsync(
            intent => intent.Status == SubmissionIntentStatus.Pending
                      || intent.Status == SubmissionIntentStatus.Dispatching,
            cancellationToken);
}