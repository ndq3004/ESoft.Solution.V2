using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace ESoft.ServiceDefaults;

public sealed class OperationalTelemetry : IDisposable
{
    public const string SourceName = "ESoft.Api";
    private readonly Meter _meter = new(SourceName);

    public ActivitySource ActivitySource { get; } = new(SourceName);
    public Counter<long> Requests { get; }
    public Counter<long> Failures { get; }
    public Histogram<double> DurationMilliseconds { get; }

    public OperationalTelemetry()
    {
        Requests = _meter.CreateCounter<long>("esoft.http.server.requests");
        Failures = _meter.CreateCounter<long>("esoft.http.server.failures");
        DurationMilliseconds = _meter.CreateHistogram<double>("esoft.http.server.duration", "ms");
    }

    public void Dispose()
    {
        ActivitySource.Dispose();
        _meter.Dispose();
    }
}
