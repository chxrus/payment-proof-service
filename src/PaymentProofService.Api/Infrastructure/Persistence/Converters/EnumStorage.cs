namespace PaymentProofService.Api.Infrastructure.Persistence.Converters;

internal static class EnumStorage
{
    public static string ToUpperCase<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        return value.ToString().ToUpperInvariant();
    }

    public static TEnum ParseDefined<TEnum>(string value)
        where TEnum : struct, Enum
    {
        if (Enum.TryParse<TEnum>(value, ignoreCase: true, out var result)
            && Enum.IsDefined(result))
        {
            return result;
        }

        throw new InvalidOperationException(
            $"Unknown {typeof(TEnum).Name} value: '{value}'.");
    }
}