namespace PaymentProofService.Api.Application.Abstractions.Provider;

public abstract record ProviderPaymentResult
{
    private ProviderPaymentResult()
    {
    }

    public sealed record Accepted(string ProviderPaymentId) : ProviderPaymentResult;

    public sealed record TemporarilyUnavailable(string Reason) : ProviderPaymentResult;
}