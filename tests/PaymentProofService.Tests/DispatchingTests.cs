using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Application.Abstractions.Provider;
using PaymentProofService.Api.Domain.Entities;
using PaymentProofService.Api.Features.PaymentDispatching;

namespace PaymentProofService.Tests;

public sealed class DispatchingTests
{
    [Fact]
    public async Task ConcurrentWorkersDispatchClaimedIntentOnlyOnce()
    {
        var repository = new InMemorySubmissionIntentRepository(CreateIntent());
        var provider = new CountingProviderClient();
        var metrics = new DispatchMetrics();
        var dispatcher = new SubmissionDispatcher(repository, provider, TimeProvider.System, metrics,
            NullLogger<SubmissionDispatcher>.Instance);

        await Task.WhenAll(dispatcher.DispatchNextAsync(CancellationToken.None),
            dispatcher.DispatchNextAsync(CancellationToken.None));

        Assert.Equal(1, provider.CallCount);
        Assert.Equal(1, repository.SentCount);
    }

    [Fact]
    public void InterruptedDispatchReturnsToPendingAndKeepsAttemptNumber()
    {
        var intent = CreateIntent();
        var attemptedAt = DateTimeOffset.UtcNow;
        intent.StartAttempt(attemptedAt);

        intent.ReturnToPending(attemptedAt.AddSeconds(1));

        Assert.Equal(1, intent.AttemptCount);
        Assert.Equal("Pending", intent.Status.ToString());
        Assert.Equal(attemptedAt.AddSeconds(1), intent.NextAttemptAt);
    }

    [Fact]
    public async Task CancellationStopsDispatchWithoutSchedulingRetry()
    {
        var repository = new InMemorySubmissionIntentRepository(CreateIntent());
        var provider = new CancelledProviderClient();
        var dispatcher = new SubmissionDispatcher(repository, provider, TimeProvider.System, new DispatchMetrics(),
            NullLogger<SubmissionDispatcher>.Instance);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => dispatcher.DispatchNextAsync(cancellation.Token));

        Assert.Equal(0, repository.RetryCount);
    }

    private static SubmissionIntent CreateIntent()
    {
        var operation = new PaymentOperation("operation-test", 100m, "RUB", null, DateTimeOffset.UtcNow);
        operation.TrySubmit(DateTimeOffset.UtcNow);
        return operation.SubmissionIntent!;
    }

    private sealed class InMemorySubmissionIntentRepository(SubmissionIntent intent) : ISubmissionIntentRepository
    {
        private int _claimed;

        public int SentCount { get; private set; }
        public int RetryCount { get; private set; }

        public Task RecoverInterruptedDispatchesAsync(DateTimeOffset recoveredAt,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<SubmissionIntent?> ClaimNextAsync(DateTimeOffset now, CancellationToken cancellationToken)
        {
            if (Interlocked.Exchange(ref _claimed, 1) != 0)
            {
                return Task.FromResult<SubmissionIntent?>(null);
            }

            intent.StartAttempt(now);
            return Task.FromResult<SubmissionIntent?>(intent);
        }

        public Task MarkSentAsync(Guid intentId, string providerPaymentId, DateTimeOffset completedAt,
            CancellationToken cancellationToken)
        {
            SentCount++;
            intent.MarkSent(completedAt);
            return Task.CompletedTask;
        }

        public Task ScheduleRetryAsync(Guid intentId, DateTimeOffset nextAttemptAt, string error,
            CancellationToken cancellationToken)
        {
            RetryCount++;
            return Task.CompletedTask;
        }

        public Task<int> CountUnfinishedAsync(CancellationToken cancellationToken) => Task.FromResult(0);
    }

    private sealed class CountingProviderClient : IProviderPaymentsClient
    {
        public int CallCount { get; private set; }

        public Task<ProviderPaymentResult> CreatePaymentAsync(ProviderPaymentCommand command,
            CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult<ProviderPaymentResult>(new ProviderPaymentResult.Accepted("provider-test"));
        }
    }

    private sealed class CancelledProviderClient : IProviderPaymentsClient
    {
        public Task<ProviderPaymentResult> CreatePaymentAsync(ProviderPaymentCommand command,
            CancellationToken cancellationToken) => Task.FromCanceled<ProviderPaymentResult>(cancellationToken);
    }
}