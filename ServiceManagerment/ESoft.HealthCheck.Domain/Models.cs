using System.Text.Json.Serialization;

namespace ESoft.HealthCheck.Domain;

public enum HealthState { Unknown, Healthy, Degraded, Unhealthy }
public enum ProcessState { NotRunning, Starting, Running, Stopping, Failed, Exited }

public sealed class HealthCheckSettings
{
    public string HealthPath { get; set; } = "/health";
    public string SwaggerPath { get; set; } = "/swagger/v1/swagger.json";
    public int RequestTimeoutSeconds { get; set; } = 5;
    public int StartupTimeoutSeconds { get; set; } = 60;
    public int ShutdownTimeoutSeconds { get; set; } = 10;
    public int RefreshIntervalSeconds { get; set; } = 30;
    public int MaxParallelHealthChecks { get; set; } = 8;
    public int DegradedResponseTimeMs { get; set; } = 500;
}

public sealed class ServiceDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public string? WorkingDirectory { get; set; }
    public string? Executable { get; set; }
    public List<string> Arguments { get; set; } = [];
    public Dictionary<string, string> EnvironmentVariables { get; set; } = [];
    public string? HealthPathOverride { get; set; }
    public string? SwaggerPathOverride { get; set; }
    public int SortOrder { get; set; }

    [JsonIgnore]
    public string DisplayLabel => string.IsNullOrWhiteSpace(DisplayName) ? Name : DisplayName;
}

public sealed class EnvironmentProfile
{
    public string Name { get; set; } = "Development";
    public List<ServiceDefinition> Services { get; set; } = [];
}

public sealed class AppConfiguration
{
    public int SchemaVersion { get; set; } = 1;
    public string ActiveEnvironment { get; set; } = "Development";
    public HealthCheckSettings GlobalSettings { get; set; } = new();
    public List<EnvironmentProfile> Environments { get; set; } = [];

    [JsonIgnore]
    public EnvironmentProfile ActiveProfile =>
        Environments.FirstOrDefault(x => string.Equals(x.Name, ActiveEnvironment, StringComparison.OrdinalIgnoreCase))
        ?? Environments.First();
}

public sealed record DependencyHealth(string Name, HealthState Status, string? Duration, string? Description);

public sealed record HealthCheckResult(
    string ServiceId,
    HealthState Status,
    int? HttpStatusCode,
    long ResponseTimeMs,
    DateTimeOffset CheckedAt,
    string? ErrorMessage,
    string? RawResponse,
    IReadOnlyList<DependencyHealth> Dependencies)
{
    public static HealthCheckResult Unknown(string serviceId) =>
        new(serviceId, HealthState.Unknown, null, 0, DateTimeOffset.MinValue, null, null, []);
}

public sealed record ProcessSnapshot(string ServiceId, ProcessState State, int? ProcessId, string? Message);

public enum ProcessLogLevel { Information, Warning, Error }
public enum ProcessLogSource { Lifecycle, StandardOutput, StandardError }

public sealed record ProcessLogEntry(
    DateTimeOffset Timestamp,
    string ServiceId,
    ProcessLogLevel Level,
    ProcessLogSource Source,
    string Message,
    int? ProcessId = null);

public sealed record SwaggerEndpoint(string Method, string Route, string Summary, string Tag);
public sealed record SwaggerDocument(string Title, string Version, IReadOnlyList<SwaggerEndpoint> Endpoints, string RawJson);
