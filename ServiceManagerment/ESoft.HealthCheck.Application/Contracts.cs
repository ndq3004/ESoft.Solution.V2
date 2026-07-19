using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Application;

public interface IConfigurationService
{
    string ConfigurationPath { get; }
    Task<AppConfiguration> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppConfiguration configuration, CancellationToken cancellationToken = default);
}

public interface IHealthCheckService
{
    Task<HealthCheckResult> CheckAsync(ServiceDefinition service, HealthCheckSettings settings, CancellationToken cancellationToken);
}

public interface IServiceProcessManager : IAsyncDisposable
{
    event EventHandler<ProcessSnapshot>? StateChanged;
    event EventHandler<ProcessLogEntry>? LogReceived;
    ProcessSnapshot GetSnapshot(string serviceId);
    IReadOnlyList<ProcessLogEntry> GetLogs();
    Task<ProcessSnapshot> StartAsync(ServiceDefinition service, HealthCheckSettings settings, CancellationToken cancellationToken);
    Task<ProcessSnapshot> StopAsync(string serviceId, TimeSpan timeout, CancellationToken cancellationToken);
    Task StopAllAsync(TimeSpan timeout, CancellationToken cancellationToken);
}

public interface ISwaggerDocumentService
{
    Task<SwaggerDocument> LoadAsync(ServiceDefinition service, HealthCheckSettings settings, bool forceRefresh, CancellationToken cancellationToken);
    void Invalidate();
}

public static class ConfigurationValidator
{
    public static IReadOnlyList<string> Validate(AppConfiguration configuration)
    {
        var errors = new List<string>();
        if (configuration.SchemaVersion != 1) errors.Add("Only schema version 1 is supported.");
        if (configuration.Environments.Count == 0) errors.Add("At least one environment is required.");
        if (configuration.GlobalSettings.MaxParallelHealthChecks is < 1 or > 64) errors.Add("Max parallel health checks must be between 1 and 64.");
        foreach (var environment in configuration.Environments)
        {
            if (string.IsNullOrWhiteSpace(environment.Name)) errors.Add("Environment name is required.");
            foreach (var duplicate in environment.Services.GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase).Where(x => x.Count() > 1))
                errors.Add($"Duplicate service id '{duplicate.Key}' in {environment.Name}.");
            foreach (var service in environment.Services)
            {
                if (string.IsNullOrWhiteSpace(service.Id)) errors.Add("Service id is required.");
                if (string.IsNullOrWhiteSpace(service.Name)) errors.Add($"Service name is required ({service.Id}).");
                if (!Uri.TryCreate(service.BaseUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                    errors.Add($"Service '{service.Name}' has an invalid base URL.");
            }
        }
        return errors;
    }
}
