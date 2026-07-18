namespace PaymentProofService.Api.Features.PaymentDispatching;

public interface ISubmissionDispatcher
{
    Task<bool> DispatchNextAsync(CancellationToken cancellationToken);
}