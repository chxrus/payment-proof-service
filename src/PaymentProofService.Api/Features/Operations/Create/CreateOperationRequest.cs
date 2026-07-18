using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace PaymentProofService.Api.Features.Operations.Create;

public sealed class CreateOperationRequest : IValidatableObject
{
    private const decimal MaxAmount = 9999999999999999.99m;

    [Required] [MaxLength(128)] public string OperationId { get; init; } = null!;

    [Required]
    [RegularExpression(@"^\d+(?:\.\d{1,2})?$", ErrorMessage =
        "Amount must be a decimal string with no more than two fractional digits.")]
    public string Amount { get; init; } = null!;

    [Required]
    [MaxLength(3)]
    [RegularExpression("^RUB$", ErrorMessage = "Only RUB currency is supported.")]
    public string Currency { get; init; } = null!;

    [MaxLength(512)] public string? Description { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!decimal.TryParse(
                Amount,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var amount))
        {
            yield return new ValidationResult(
                "Amount must be a valid decimal value.",
                [nameof(Amount)]);
            yield break;
        }

        switch (amount)
        {
            case <= 0:
                yield return new ValidationResult(
                    "Amount must be greater than zero.",
                    [nameof(Amount)]);
                break;
            case > MaxAmount:
                yield return new ValidationResult(
                    $"Amount must not exceed {MaxAmount.ToString(CultureInfo.InvariantCulture)}.",
                    [nameof(Amount)]);
                break;
        }
    }
}