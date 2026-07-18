namespace PaymentProofService.Api.Features.Operations.Create;

public sealed record CreateOperationResponse(
    string OperationId,
    string Amount,
    string Currency,
    string? Description,
    string Status,
    string? ProviderPaymentId);