using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Application.Abstractions.Persistence;

public interface IPaymentOperationRepository
{
    Task<bool> TryCreateAsync(
        PaymentOperation operation,
        CancellationToken cancellationToken);
}
