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
}