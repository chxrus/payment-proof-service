using PaymentProofService.Api.Domain.Enums;

namespace PaymentProofService.Api.Domain.Entities;

public sealed class PaymentOperation
{
    private PaymentOperation()
    {
    }

    public PaymentOperation(
        string operationId,
        decimal amount,
        string currency,
        string? description,
        DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                amount,
                "Amount must be greater than zero.");
        }

        if (currency != "RUB")
        {
            throw new ArgumentException(
                "Only RUB currency is supported.",
                nameof(currency));
        }

        OperationId = operationId;
        Amount = amount;
        Currency = currency;
        Description = description;
        Status = OperationStatus.Created;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public string OperationId { get; private set; } = null!;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = null!;
    public string? Description { get; private set; }
    public OperationStatus Status { get; private set; }
    public string? ProviderPaymentId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public ICollection<OperationEvent> Events { get; } =
        new List<OperationEvent>();

    public SubmissionIntent? SubmissionIntent { get; private set; }
}