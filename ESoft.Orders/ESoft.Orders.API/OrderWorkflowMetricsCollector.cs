using System.Diagnostics.Metrics;
using ESoft.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Orders.API;

public sealed class OrderWorkflowMetricsCollector(
    IServiceScopeFactory scopeFactory,
    ILogger<OrderWorkflowMetricsCollector> logger) : BackgroundService
{
    public const string MeterName = "ESoft.Orders.Workflow";
    private readonly Meter _meter = new(MeterName);
    private IReadOnlyDictionary<string, long> _workflowCounts = new Dictionary<string, long>();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                await RefreshAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Unable to refresh Order Saga metrics.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var counts = await db.OrderWorkflows.AsNoTracking()
            .GroupBy(workflow => workflow.CurrentState)
            .Select(group => new { State = group.Key, Count = group.LongCount() })
            .ToListAsync(cancellationToken);
        _workflowCounts = counts.ToDictionary(item => item.State, item => item.Count, StringComparer.Ordinal);
    }

    public OrderWorkflowMetricsCollector Initialize()
    {
        _meter.CreateObservableGauge(
            "esoft.orders.workflows",
            () => _workflowCounts.Select(pair => new Measurement<long>(pair.Value,
                new KeyValuePair<string, object?>("state", pair.Key))),
            unit: "workflows",
            description: "Current Order Saga instances by state.");
        return this;
    }

    public override void Dispose()
    {
        _meter.Dispose();
        base.Dispose();
    }
}
