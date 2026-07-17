namespace PaymentProofService.Api.Domain;

public sealed class OperationEvent
{
    private OperationEvent()
    {
    }

    public OperationEvent(
        string operationId,
        string type,
        OperationStatus? fromStatus,
        OperationStatus toStatus,
        string message,
        DateTimeOffset occurredAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        if (fromStatus.HasValue && !Enum.IsDefined(fromStatus.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(fromStatus), fromStatus, null);
        }

        if (!Enum.IsDefined(toStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(toStatus), toStatus, null);
        }

        OperationId = operationId;
        Type = type;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Message = message;
        OccurredAt = occurredAt;
    }

    public long EventId { get; private set; }
    public string OperationId { get; private set; } = null!;
    public string Type { get; private set; } = null!;
    public OperationStatus? FromStatus { get; private set; }
    public OperationStatus ToStatus { get; private set; }
    public string Message { get; private set; } = null!;

    public DateTimeOffset OccurredAt { get; private set; }

    public PaymentOperation Operation { get; private set; } = null!;
}