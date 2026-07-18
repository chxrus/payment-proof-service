using System.Globalization;
using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Features.Operations.Create;

public sealed class CreateOperationHandler(
    IPaymentOperationRepository repository,
    TimeProvider timeProvider)
    : ICreateOperationHandler
{
    public async Task<CreateOperationResult> HandleAsync(
        CreateOperationCommand command,
        CancellationToken cancellationToken)
    {
        var occurredAt = timeProvider.GetUtcNow();
        var operation = new PaymentOperation(
            command.OperationId,
            command.Amount,
            command.Currency,
            command.Description,
            occurredAt);
        var isCreated = await repository.TryCreateAsync(
            operation,
            cancellationToken);

        if (!isCreated)
        {
            return new CreateOperationResult.AlreadyExists();
        }

        return new CreateOperationResult.Created(new CreateOperationResponse(
            operation.OperationId,
            operation.Amount.ToString("0.00", CultureInfo.InvariantCulture),
            operation.Currency,
            operation.Description,
            operation.Status.ToString().ToUpperInvariant(),
            operation.ProviderPaymentId));
    }
}