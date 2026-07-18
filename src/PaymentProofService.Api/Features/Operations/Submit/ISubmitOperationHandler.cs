namespace PaymentProofService.Api.Features.Operations.Submit;

public interface ISubmitOperationHandler
{
    Task<SubmitOperationResult> HandleAsync(
        string operationId,
        CancellationToken cancellationToken);
}