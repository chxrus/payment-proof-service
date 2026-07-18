namespace PaymentProofService.Api.Features.Operations.Create;

public interface ICreateOperationHandler
{
    Task<CreateOperationResult> HandleAsync(
        CreateOperationCommand command,
        CancellationToken cancellationToken);
}