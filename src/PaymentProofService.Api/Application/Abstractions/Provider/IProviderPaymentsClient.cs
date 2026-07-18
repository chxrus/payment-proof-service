namespace PaymentProofService.Api.Application.Abstractions.Provider;

public interface IProviderPaymentsClient
{
    Task<ProviderPaymentResult> CreatePaymentAsync(
        ProviderPaymentCommand command,
        CancellationToken cancellationToken);
}