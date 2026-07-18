using PaymentProofService.Api.Domain.Enums;

namespace PaymentProofService.Api.Domain.Entities;

public sealed class SubmissionIntent
{
    private SubmissionIntent()
    {
    }

    public SubmissionIntent(
        string operationId,
        DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationId);

        Id = Guid.NewGuid();
        OperationId = operationId;
        Status = SubmissionIntentStatus.Pending;
        NextAttemptAt = createdAt;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string OperationId { get; private set; } = null!;
    public SubmissionIntentStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset NextAttemptAt { get; private set; }
    public DateTimeOffset? LastAttemptAt { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public PaymentOperation Operation { get; private set; } = null!;

    internal void AttachOperation(PaymentOperation operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (operation.OperationId != OperationId)
        {
            throw new InvalidOperationException("Submission intent must belong to its operation.");
        }

        Operation = operation;
    }

    public void StartAttempt(DateTimeOffset attemptedAt)
    {
        Status = SubmissionIntentStatus.Dispatching;
        AttemptCount++;
        LastAttemptAt = attemptedAt;
        UpdatedAt = attemptedAt;
        LastError = null;
    }

    public void ScheduleRetry(DateTimeOffset nextAttemptAt, string error, DateTimeOffset updatedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);

        if (Status != SubmissionIntentStatus.Dispatching)
        {
            return;
        }

        Status = SubmissionIntentStatus.Pending;
        NextAttemptAt = nextAttemptAt;
        LastError = error;
        UpdatedAt = updatedAt;
    }

    public void MarkSent(DateTimeOffset completedAt)
    {
        if (Status == SubmissionIntentStatus.Sent)
        {
            return;
        }

        Status = SubmissionIntentStatus.Sent;
        CompletedAt = completedAt;
        UpdatedAt = completedAt;
    }

    public void ReturnToPending(DateTimeOffset nextAttemptAt)
    {
        if (Status is not (SubmissionIntentStatus.Dispatching or SubmissionIntentStatus.Sent))
        {
            return;
        }

        Status = SubmissionIntentStatus.Pending;
        NextAttemptAt = nextAttemptAt;
        UpdatedAt = nextAttemptAt;
    }
}