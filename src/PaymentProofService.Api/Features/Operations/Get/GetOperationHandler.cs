using PaymentProofService.Api.Application.Abstractions.Persistence;

namespace PaymentProofService.Api.Features.Operations.Get;

public sealed class GetOperationHandler(IPaymentOperationRepository repository)
    : IGetOperationHandler
{
    public async Task<OperationResponse?> HandleAsync(
        string operationId,
        CancellationToken cancellationToken)
    {
        var operation = await repository.GetAsync(operationId, cancellationToken);

        return operation is null
            ? null
            : OperationResponse.From(operation);
    }
}