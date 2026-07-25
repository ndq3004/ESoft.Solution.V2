using ESoft.Orders.Infrastructure.Sagas;
using Microsoft.Extensions.Options;

namespace ESoft.Orders.API;

public sealed class OrderWorkflowReconciliationWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<OrderWorkflowOptions> options,
    ILogger<OrderWorkflowReconciliationWorker> logger) : BackgroundService
{
    private readonly TimeSpan _interval =
        options.Value.ReconciliationInterval < TimeSpan.FromSeconds(10)
            ? TimeSpan.FromSeconds(10)
            : options.Value.ReconciliationInterval;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var recovery = scope.ServiceProvider.GetRequiredService<IOrderWorkflowRecoveryService>();
                var count = await recovery.ReconcileOverdueAsync(stoppingToken);
                if (count > 0)
                    logger.LogWarning("Reconciliation triggered recovery for {WorkflowCount} overdue workflows.", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Order workflow reconciliation cycle failed.");
            }
        }
    }
}
