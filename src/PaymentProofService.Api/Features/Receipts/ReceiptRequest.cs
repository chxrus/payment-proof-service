using System.ComponentModel.DataAnnotations;

namespace PaymentProofService.Api.Features.Receipts;

public sealed class ReceiptRequest
{
    [Required] [MaxLength(128)] public string ProviderPaymentId { get; init; } = null!;

    [Required] [MaxLength(128)] public string OperationId { get; init; } = null!;

    [Required]
    [RegularExpression("^(COMPLETED|REJECTED)$")]
    public string Result { get; init; } = null!;

    [Required] [MaxLength(512)] public string Message { get; init; } = null!;

    [Required] public DateTimeOffset? OccurredAt { get; init; }
}