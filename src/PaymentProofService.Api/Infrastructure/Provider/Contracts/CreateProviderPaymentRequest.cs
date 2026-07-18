namespace PaymentProofService.Api.Infrastructure.Provider.Contracts;

public sealed record CreateProviderPaymentRequest(
    string OperationId,
    string Amount,
    string Currency);