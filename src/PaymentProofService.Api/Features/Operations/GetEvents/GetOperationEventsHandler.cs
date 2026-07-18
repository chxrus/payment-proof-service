using PaymentProofService.Api.Application.Abstractions.Persistence;

namespace PaymentProofService.Api.Features.Operations.GetEvents;

public sealed class GetOperationEventsHandler(IPaymentOperationRepository repository)
    : IGetOperationEventsHandler
{
    public async Task<GetOperationEventsResult> HandleAsync(
        string operationId,
        CancellationToken cancellationToken)
    {
        var operation = await repository.GetAsync(operationId, cancellationToken);
        if (operation is null)
        {
            return new GetOperationEventsResult.NotFound();
        }

        var events = await repository.GetEventsAsync(operationId, cancellationToken);
        var response = events
            .Select(OperationEventResponse.From)
            .ToArray();

        return new GetOperationEventsResult.Found(response);
    }
}