using System.Globalization;
using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Features.Operations;

public sealed record OperationResponse(
    string OperationId,
    string Amount,
    string Currency,
    string? Description,
    string Status,
    string? ProviderPaymentId)
{
    public static OperationResponse From(PaymentOperation operation)
    {
        return new OperationResponse(
            operation.OperationId,
            operation.Amount.ToString("0.00", CultureInfo.InvariantCulture),
            operation.Currency,
            operation.Description,
            operation.Status.ToString().ToUpperInvariant(),
            operation.ProviderPaymentId);
    }
}