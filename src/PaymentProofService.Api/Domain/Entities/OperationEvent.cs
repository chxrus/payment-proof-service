using PaymentProofService.Api.Domain.Enums;

namespace PaymentProofService.Api.Domain.Entities;

public sealed class OperationEvent
{
    private OperationEvent()
    {
    }

    public OperationEvent(
        string operationId,
        OperationEventType type,
        OperationStatus? fromStatus,
        OperationStatus toStatus,
        string message,
        DateTimeOffset occurredAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        if (fromStatus.HasValue && !Enum.IsDefined(fromStatus.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(fromStatus), fromStatus, null);
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, null);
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
    public OperationEventType Type { get; private set; }
    public OperationStatus? FromStatus { get; private set; }
    public OperationStatus ToStatus { get; private set; }
    public string Message { get; private set; } = null!;
    public DateTimeOffset OccurredAt { get; private set; }

    public PaymentOperation Operation { get; private set; } = null!;
}