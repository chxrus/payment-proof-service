namespace PaymentProofService.Api.Application.Abstractions.Persistence;

public enum ReceiveReceiptOutcome
{
    Applied,
    Ignored,
    ProviderPaymentIdConflict,
    NotFound,
}