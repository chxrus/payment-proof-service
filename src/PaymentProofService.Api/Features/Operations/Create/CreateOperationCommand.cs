namespace PaymentProofService.Api.Features.Operations.Create;

public sealed record CreateOperationCommand(
    string OperationId,
    decimal Amount,
    string Currency,
    string? Description);