namespace PaymentProofService.Api.Features.Operations.GetEvents;

public interface IGetOperationEventsHandler
{
    Task<GetOperationEventsResult> HandleAsync(
        string operationId,
        CancellationToken cancellationToken);
}