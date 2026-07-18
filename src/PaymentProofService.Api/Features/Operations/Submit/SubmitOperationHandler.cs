using PaymentProofService.Api.Application.Abstractions.Persistence;

namespace PaymentProofService.Api.Features.Operations.Submit;

public sealed class SubmitOperationHandler(
    IPaymentOperationRepository repository,
    TimeProvider timeProvider)
    : ISubmitOperationHandler
{
    public async Task<SubmitOperationResult> HandleAsync(
        string operationId,
        CancellationToken cancellationToken)
    {
        var persistenceResult = await repository.SubmitAsync(
            operationId,
            timeProvider.GetUtcNow(),
            cancellationToken);

        if (persistenceResult.Operation is null)
        {
            return new SubmitOperationResult.NotFound();
        }

        var response = OperationResponse.From(persistenceResult.Operation);

        return persistenceResult.IsNewSubmission
            ? new SubmitOperationResult.Accepted(response)
            : new SubmitOperationResult.Current(response);
    }
}