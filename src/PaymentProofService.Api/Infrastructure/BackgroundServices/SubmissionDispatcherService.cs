using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Features.PaymentDispatching;

namespace PaymentProofService.Api.Infrastructure.BackgroundServices;

public sealed class SubmissionDispatcherService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    DispatchMetrics metrics,
    ILogger<SubmissionDispatcherService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RecoverInterruptedDispatchesAsync(stoppingToken);
        await UpdateUnfinishedOperationsMetricAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1), timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<ISubmissionDispatcher>();
                await dispatcher.DispatchNextAsync(stoppingToken);
                var repository = scope.ServiceProvider.GetRequiredService<ISubmissionIntentRepository>();
                metrics.SetUnfinishedOperations(await repository.CountUnfinishedAsync(stoppingToken));
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Submission dispatcher iteration failed");
            }
        }
    }

    private async Task RecoverInterruptedDispatchesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ISubmissionIntentRepository>();
        await repository.RecoverInterruptedDispatchesAsync(timeProvider.GetUtcNow(), cancellationToken);
    }

    private async Task UpdateUnfinishedOperationsMetricAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ISubmissionIntentRepository>();
        metrics.SetUnfinishedOperations(await repository.CountUnfinishedAsync(cancellationToken));
    }
}