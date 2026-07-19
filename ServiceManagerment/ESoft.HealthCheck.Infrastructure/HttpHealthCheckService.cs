using System.Diagnostics;
using System.Text.Json;
using ESoft.HealthCheck.Application;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Infrastructure;

public sealed class HttpHealthCheckService(HttpClient httpClient) : IHealthCheckService
{
    public async Task<HealthCheckResult> CheckAsync(ServiceDefinition service, HealthCheckSettings settings, CancellationToken cancellationToken)
    {
        var path = string.IsNullOrWhiteSpace(service.HealthPathOverride) ? settings.HealthPath : service.HealthPathOverride;
        var uri = new Uri(new Uri(service.BaseUrl.TrimEnd('/') + "/"), path!.TrimStart('/'));
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.RequestTimeoutSeconds));
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            var raw = await ReadBoundedAsync(response.Content, 1_000_000, timeout.Token);
            stopwatch.Stop();
            var (explicitState, dependencies) = Parse(raw);
            var state = explicitState switch
            {
                HealthState.Unhealthy => HealthState.Unhealthy,
                HealthState.Degraded => HealthState.Degraded,
                _ when !response.IsSuccessStatusCode => HealthState.Unhealthy,
                _ when stopwatch.ElapsedMilliseconds >= settings.DegradedResponseTimeMs => HealthState.Degraded,
                _ => HealthState.Healthy
            };
            return new(service.Id, state, (int)response.StatusCode, stopwatch.ElapsedMilliseconds, DateTimeOffset.Now, null, raw, dependencies);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(service.Id, HealthState.Unhealthy, null, stopwatch.ElapsedMilliseconds, DateTimeOffset.Now, "Request timed out.", null, []);
        }
        catch (HttpRequestException exception)
        {
            return new(service.Id, HealthState.Unhealthy, null, stopwatch.ElapsedMilliseconds, DateTimeOffset.Now, exception.Message, null, []);
        }
    }

    private static async Task<string> ReadBoundedAsync(HttpContent content, int limit, CancellationToken token)
    {
        await using var stream = await content.ReadAsStreamAsync(token);
        using var reader = new StreamReader(stream);
        var buffer = new char[8192];
        var result = new System.Text.StringBuilder();
        while (result.Length < limit)
        {
            var read = await reader.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, limit - result.Length)), token);
            if (read == 0) break;
            result.Append(buffer, 0, read);
        }
        return result.ToString();
    }

    private static (HealthState? State, IReadOnlyList<DependencyHealth> Dependencies) Parse(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (null, []);
        try
        {
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;
            var status = GetString(root, "status")?.ToLowerInvariant() switch
            {
                "healthy" => HealthState.Healthy,
                "degraded" => HealthState.Degraded,
                "unhealthy" => HealthState.Unhealthy,
                _ => (HealthState?)null
            };
            var dependencies = new List<DependencyHealth>();
            var entries = GetProperty(root, "entries") ?? GetProperty(root, "checks");
            if (entries is { ValueKind: JsonValueKind.Object })
            {
                foreach (var property in entries.Value.EnumerateObject())
                {
                    var value = property.Value;
                    var childStatus = GetString(value, "status")?.ToLowerInvariant() switch
                    {
                        "healthy" => HealthState.Healthy,
                        "degraded" => HealthState.Degraded,
                        "unhealthy" => HealthState.Unhealthy,
                        _ => HealthState.Unknown
                    };
                    dependencies.Add(new(property.Name, childStatus, GetString(value, "duration"), GetString(value, "description")));
                }
            }
            return (status, dependencies);
        }
        catch (JsonException) { return (null, []); }
    }

    private static JsonElement? GetProperty(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)) return property.Value;
        return null;
    }

    private static string? GetString(JsonElement element, string name)
    {
        var value = GetProperty(element, name);
        return value is { ValueKind: JsonValueKind.String } ? value.Value.GetString() : value?.ToString();
    }
}

