using PaymentProofService.Api.Domain.Enums;

namespace PaymentProofService.Api.Domain.Entities;

public sealed class PaymentOperation
{
    private readonly List<OperationEvent> _events = [];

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
        _events.Add(new OperationEvent(
            operationId,
            OperationEventType.Created,
            fromStatus: null,
            OperationStatus.Created,
            "Operation created",
            createdAt));
    }

    public string OperationId { get; private set; } = null!;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = null!;
    public string? Description { get; private set; }
    public OperationStatus Status { get; private set; }
    public string? ProviderPaymentId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<OperationEvent> Events => _events;

    public SubmissionIntent? SubmissionIntent { get; private set; }

    public bool TrySubmit(DateTimeOffset submittedAt)
    {
        if (Status != OperationStatus.Created)
        {
            return false;
        }

        var previousStatus = Status;
        Status = OperationStatus.Processing;
        UpdatedAt = submittedAt;
        SubmissionIntent = new SubmissionIntent(OperationId, submittedAt);
        _events.Add(new OperationEvent(
            OperationId,
            OperationEventType.Submitted,
            previousStatus,
            OperationStatus.Processing,
            "Operation submitted",
            submittedAt));

        return true;
    }

    public void SetProviderPaymentId(string providerPaymentId, DateTimeOffset updatedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerPaymentId);

        if (ProviderPaymentId is not null && ProviderPaymentId != providerPaymentId)
        {
            throw new InvalidOperationException("Provider payment ID cannot be changed.");
        }

        ProviderPaymentId = providerPaymentId;
        UpdatedAt = updatedAt;
    }
}