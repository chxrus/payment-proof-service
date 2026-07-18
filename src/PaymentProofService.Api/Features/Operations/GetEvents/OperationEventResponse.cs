using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Features.Operations.GetEvents;

public sealed record OperationEventResponse(
    long EventId,
    string Type,
    string? FromStatus,
    string ToStatus,
    string Message,
    DateTimeOffset OccurredAt)
{
    public static OperationEventResponse From(OperationEvent operationEvent)
    {
        return new OperationEventResponse(
            operationEvent.EventId,
            operationEvent.Type.ToString().ToUpperInvariant(),
            operationEvent.FromStatus?.ToString().ToUpperInvariant(),
            operationEvent.ToStatus.ToString().ToUpperInvariant(),
            operationEvent.Message,
            operationEvent.OccurredAt);
    }
}