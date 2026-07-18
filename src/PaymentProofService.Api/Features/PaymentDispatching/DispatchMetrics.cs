using System.Diagnostics.Metrics;

namespace PaymentProofService.Api.Features.PaymentDispatching;

public sealed class DispatchMetrics : IDisposable
{
    private const string MeterName = "PaymentProofService.Dispatching";

    private readonly Meter _meter = new(MeterName);
    private readonly Counter<long> _retries;
    private int _unfinishedOperations;
    private long _retryCount;

    public DispatchMetrics()
    {
        _retries = _meter.CreateCounter<long>("payment_dispatch_retries_total", unit: "{retry}");
        _meter.CreateObservableGauge(
            "payment_dispatch_unfinished_operations",
            () => Volatile.Read(ref _unfinishedOperations),
            unit: "{operation}");
    }

    public void RecordRetry()
    {
        _retries.Add(1);
        Interlocked.Increment(ref _retryCount);
    }

    public void SetUnfinishedOperations(int count) => Interlocked.Exchange(ref _unfinishedOperations, count);

    public string GetPrometheusPayload() => $"""
                                             # HELP payment_dispatch_unfinished_operations Number of operations waiting for provider dispatch.
                                             # TYPE payment_dispatch_unfinished_operations gauge
                                             payment_dispatch_unfinished_operations {Volatile.Read(ref _unfinishedOperations)}
                                             # HELP payment_dispatch_retries_total Number of provider dispatch retries.
                                             # TYPE payment_dispatch_retries_total counter
                                             payment_dispatch_retries_total {Interlocked.Read(ref _retryCount)}
                                             """;

    public void Dispose() => _meter.Dispose();
}