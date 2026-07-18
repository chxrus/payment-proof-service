namespace PaymentProofService.Api.Features.Operations.GetEvents;

public abstract record GetOperationEventsResult
{
    private GetOperationEventsResult()
    {
    }

    public sealed record Found(IReadOnlyList<OperationEventResponse> Events)
        : GetOperationEventsResult;

    public sealed record NotFound : GetOperationEventsResult;
}