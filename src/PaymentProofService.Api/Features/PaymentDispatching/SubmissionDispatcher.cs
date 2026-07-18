using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Application.Abstractions.Provider;
using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Features.PaymentDispatching;

public sealed class SubmissionDispatcher(
    ISubmissionIntentRepository repository,
    IProviderPaymentsClient providerPaymentsClient,
    TimeProvider timeProvider,
    DispatchMetrics metrics,
    ILogger<SubmissionDispatcher> logger) : ISubmissionDispatcher
{
    private const int MaximumRetryDelaySeconds = 30;
    private const double JitterFraction = 0.2;

    public async Task<bool> DispatchNextAsync(CancellationToken cancellationToken)
    {
        var intent = await repository.ClaimNextAsync(timeProvider.GetUtcNow(), cancellationToken);
        if (intent is null)
        {
            return false;
        }

        try
        {
            var result = await providerPaymentsClient.CreatePaymentAsync(
                new ProviderPaymentCommand(
                    intent.OperationId,
                    intent.Operation.Amount,
                    intent.Operation.Currency),
                cancellationToken);

            switch (result)
            {
                case ProviderPaymentResult.Accepted accepted:
                    await repository.MarkSentAsync(
                        intent.Id,
                        accepted.ProviderPaymentId,
                        timeProvider.GetUtcNow(),
                        cancellationToken);
                    logger.LogInformation(
                        "Provider accepted operation {OperationId} as {ProviderPaymentId} on attempt {Attempt}",
                        intent.OperationId,
                        accepted.ProviderPaymentId,
                        intent.AttemptCount);
                    break;
                case ProviderPaymentResult.TemporarilyUnavailable unavailable:
                    await ScheduleRetryAsync(intent, unavailable.Reason, cancellationToken);
                    break;
                default:
                    throw new InvalidOperationException("Unknown provider payment result.");
            }
        }
        catch (HttpRequestException exception)
        {
            await ScheduleRetryAsync(intent, exception.Message, cancellationToken);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            await ScheduleRetryAsync(intent, exception.Message, cancellationToken);
        }

        return true;
    }

    private async Task ScheduleRetryAsync(
        SubmissionIntent intent,
        string error,
        CancellationToken cancellationToken)
    {
        var baseDelaySeconds = Math.Min(
            MaximumRetryDelaySeconds,
            Math.Pow(2, Math.Min(intent.AttemptCount, 5)));
        var jitterMultiplier = 1 + Random.Shared.NextDouble() * 2 * JitterFraction - JitterFraction;
        var delay = TimeSpan.FromSeconds(Math.Min(MaximumRetryDelaySeconds, baseDelaySeconds * jitterMultiplier));
        var nextAttemptAt = timeProvider.GetUtcNow().Add(delay);
        await repository.ScheduleRetryAsync(intent.Id, nextAttemptAt, error, cancellationToken);
        metrics.RecordRetry();
        logger.LogWarning(
            "Provider dispatch failed for operation {OperationId} as {ProviderPaymentId}; retry {Attempt} at {NextAttemptAt}: {Error}",
            intent.OperationId,
            null,
            intent.AttemptCount,
            nextAttemptAt,
            error);
    }
}