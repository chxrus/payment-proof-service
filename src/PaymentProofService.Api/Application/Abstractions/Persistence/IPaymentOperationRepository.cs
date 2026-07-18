using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Application.Abstractions.Persistence;

public interface IPaymentOperationRepository
{
    Task<bool> TryCreateAsync(
        PaymentOperation operation,
        CancellationToken cancellationToken);

    Task<PaymentOperation?> GetAsync(
        string operationId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OperationEvent>> GetEventsAsync(
        string operationId,
        CancellationToken cancellationToken);

    Task<SubmitOperationOutcome> SubmitAsync(
        string operationId,
        DateTimeOffset submittedAt,
        CancellationToken cancellationToken);

    Task<ReceiveReceiptOutcome> ReceiveReceiptAsync(
        string operationId,
        string providerPaymentId,
        string result,
        string message,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken);
}