namespace PaymentProofService.Api.Features.Operations.Get;

public interface IGetOperationHandler
{
    Task<OperationResponse?> HandleAsync(
        string operationId,
        CancellationToken cancellationToken);
}