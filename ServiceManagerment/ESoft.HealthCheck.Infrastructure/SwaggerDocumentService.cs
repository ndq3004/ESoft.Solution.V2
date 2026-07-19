using System.Collections.Concurrent;
using System.Text.Json;
using ESoft.HealthCheck.Application;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Infrastructure;

public sealed class SwaggerDocumentService(HttpClient httpClient) : ISwaggerDocumentService
{
    private readonly ConcurrentDictionary<string, SwaggerDocument> _cache = new();

    public async Task<SwaggerDocument> LoadAsync(ServiceDefinition service, HealthCheckSettings settings, bool forceRefresh, CancellationToken cancellationToken)
    {
        var path = string.IsNullOrWhiteSpace(service.SwaggerPathOverride) ? settings.SwaggerPath : service.SwaggerPathOverride;
        var url = new Uri(new Uri(service.BaseUrl.TrimEnd('/') + "/"), path!.TrimStart('/')).ToString();
        if (!forceRefresh && _cache.TryGetValue(url, out var cached)) return cached;
        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (json.Length > 5_000_000) throw new InvalidDataException("OpenAPI document is larger than 5 MB.");
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var title = TryText(root, "info", "title") ?? service.DisplayLabel;
        var version = TryText(root, "info", "version") ?? "Unknown";
        var endpoints = new List<SwaggerEndpoint>();
        if (root.TryGetProperty("paths", out var paths))
        {
            foreach (var route in paths.EnumerateObject())
            foreach (var operation in route.Value.EnumerateObject())
            {
                if (!new[] { "get", "post", "put", "patch", "delete", "head", "options" }.Contains(operation.Name)) continue;
                var tag = operation.Value.TryGetProperty("tags", out var tags) && tags.GetArrayLength() > 0 ? tags[0].GetString() ?? "Untagged" : "Untagged";
                var summary = operation.Value.TryGetProperty("summary", out var text) ? text.GetString() ?? string.Empty : string.Empty;
                endpoints.Add(new(operation.Name.ToUpperInvariant(), route.Name, summary, tag));
            }
        }
        var result = new SwaggerDocument(title, version, endpoints.OrderBy(x => x.Tag).ThenBy(x => x.Route).ToArray(), json);
        _cache[url] = result;
        return result;
    }

    public void Invalidate() => _cache.Clear();

    private static string? TryText(JsonElement root, string parent, string child) =>
        root.TryGetProperty(parent, out var node) && node.TryGetProperty(child, out var value) ? value.GetString() : null;
}

