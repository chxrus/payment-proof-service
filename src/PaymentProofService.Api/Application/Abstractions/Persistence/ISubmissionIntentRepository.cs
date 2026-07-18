using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Application.Abstractions.Persistence;

public interface ISubmissionIntentRepository
{
    Task RecoverInterruptedDispatchesAsync(DateTimeOffset recoveredAt, CancellationToken cancellationToken);

    Task<SubmissionIntent?> ClaimNextAsync(DateTimeOffset now, CancellationToken cancellationToken);

    Task MarkSentAsync(Guid intentId, string providerPaymentId, DateTimeOffset completedAt,
        CancellationToken cancellationToken);

    Task ScheduleRetryAsync(Guid intentId, DateTimeOffset nextAttemptAt, string error,
        CancellationToken cancellationToken);

    Task<int> CountUnfinishedAsync(CancellationToken cancellationToken);
}