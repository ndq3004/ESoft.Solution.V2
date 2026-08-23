using System.Diagnostics.Metrics;

namespace ESoft.Promotions.API;

public sealed class PromotionMetrics : IDisposable
{
    private readonly Meter _meter = new("ESoft.Promotions");
    public Counter<long> Evaluations { get; }
    public Counter<long> Rejections { get; }
    public Counter<long> Redemptions { get; }
    public PromotionMetrics()
    {
        Evaluations = _meter.CreateCounter<long>("promotions.evaluations");
        Rejections = _meter.CreateCounter<long>("promotions.rejections");
        Redemptions = _meter.CreateCounter<long>("promotions.redemptions");
    }
    public void Dispose() => _meter.Dispose();
}
