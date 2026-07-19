using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Application;

public sealed class HealthRefreshCoordinator(IHealthCheckService healthCheckService)
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<IReadOnlyList<HealthCheckResult>> RefreshAsync(
        IEnumerable<ServiceDefinition> services,
        HealthCheckSettings settings,
        CancellationToken cancellationToken)
    {
        if (!await _gate.WaitAsync(0, cancellationToken)) return [];
        try
        {
            using var parallelism = new SemaphoreSlim(Math.Clamp(settings.MaxParallelHealthChecks, 1, 64));
            var tasks = services.Where(x => x.Enabled).Select(async service =>
            {
                await parallelism.WaitAsync(cancellationToken);
                try { return await healthCheckService.CheckAsync(service, settings, cancellationToken); }
                finally { parallelism.Release(); }
            });
            return await Task.WhenAll(tasks);
        }
        finally { _gate.Release(); }
    }
}

