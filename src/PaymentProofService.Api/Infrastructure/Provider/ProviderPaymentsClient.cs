using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using PaymentProofService.Api.Application.Abstractions.Provider;
using PaymentProofService.Api.Infrastructure.Provider.Contracts;

namespace PaymentProofService.Api.Infrastructure.Provider;

public sealed class ProviderPaymentsClient(HttpClient httpClient) : IProviderPaymentsClient
{
    public async Task<ProviderPaymentResult> CreatePaymentAsync(
        ProviderPaymentCommand command,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "payments");
        request.Content = JsonContent.Create(new CreateProviderPaymentRequest(
            command.OperationId,
            command.Amount.ToString("0.00", CultureInfo.InvariantCulture),
            command.Currency));
        request.Headers.Add("Idempotency-Key", command.OperationId);
        request.Headers.Add("X-Correlation-ID", command.OperationId);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                return new ProviderPaymentResult.TemporarilyUnavailable("Provider returned 503 Service Unavailable.");
            }

            if (response.StatusCode != HttpStatusCode.Accepted)
            {
                throw new HttpRequestException(
                    $"Provider returned {(int)response.StatusCode} ({response.ReasonPhrase}).",
                    null,
                    response.StatusCode);
            }

            var payload = await response.Content.ReadFromJsonAsync<CreateProviderPaymentResponse>(cancellationToken);
            return string.IsNullOrWhiteSpace(payload?.ProviderPaymentId)
                ? throw new HttpRequestException("Provider response does not contain providerPaymentId.")
                : new ProviderPaymentResult.Accepted(payload.ProviderPaymentId);
        }
        catch (HttpRequestException exception) when (exception.StatusCode is null)
        {
            return new ProviderPaymentResult.TemporarilyUnavailable(exception.Message);
        }
    }
}