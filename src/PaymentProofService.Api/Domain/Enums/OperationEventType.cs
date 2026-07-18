namespace PaymentProofService.Api.Domain.Enums;

public enum OperationEventType
{
    Created,
    Submitted,
    ProcessingStarted,
    Completed,
    Rejected,
    ReceiptIgnored,
}