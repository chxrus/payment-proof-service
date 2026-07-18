namespace PaymentProofService.Api.Application.Abstractions.Provider;

public sealed record ProviderPaymentCommand(
    string OperationId,
    decimal Amount,
    string Currency);