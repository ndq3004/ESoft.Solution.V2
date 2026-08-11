using System.Net.Http.Json;
using System.Text.Json;
using ESoft.Products.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ESoft.Products.Infrastructure.Persistence;

/// <summary>
/// Development-only bootstrap for the Search projection. Search remains the
/// runtime owner of this index through its event consumers.
/// </summary>
public sealed class OpenSearchCatalogSeedIndexer(
    ProductsDbContext dbContext,
    IConfiguration configuration,
    ILogger<OpenSearchCatalogSeedIndexer> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task TryIndexAsync(CancellationToken cancellationToken)
    {
        var section = configuration.GetSection("CatalogSeed:OpenSearch");
        if (!bool.TryParse(section["Enabled"], out var enabled) || !enabled) return;

        var baseUrl = section["BaseUrl"];
        var indexName = section["IndexName"];
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(indexName))
        {
            logger.LogWarning("Catalog seed OpenSearch indexing is enabled but not configured.");
            return;
        }

        using var client = new HttpClient
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(3)
        };

        try
        {
            using var probe = await client.GetAsync("", cancellationToken);
            if (!probe.IsSuccessStatusCode)
            {
                logger.LogWarning("OpenSearch is unavailable during catalog seed (HTTP {StatusCode}).", probe.StatusCode);
                return;
            }

            var now = DateTimeOffset.UtcNow;
            var products = await dbContext.Products
                .AsNoTracking()
                .Include("_brand")
                .Include("_categories")
                .Include("_variants._prices")
                .Include("_attributes")
                .Where(product => product.Lifecycle == ProductLifecycle.Published && product.IsActive)
                .ToListAsync(cancellationToken);

            foreach (var product in products)
            {
                var variants = product.Variants
                    .Select(variant => new SeedVariant(
                        variant.Id,
                        variant.Sku.Value,
                        TryCurrentPrice(variant, now),
                        variant.IsActive && variant.InStock))
                    .ToArray();
                var prices = variants.Where(variant => variant.IsAvailable && variant.Price is not null)
                    .Select(variant => variant.Price!.Value)
                    .ToArray();
                var document = new SeedDocument(
                    product.Id,
                    product.Name,
                    product.Description,
                    product.Category,
                    product.Brand,
                    prices.Length == 0 ? 0m : prices.Min(),
                    product.Rating,
                    variants.Any(variant => variant.IsAvailable),
                    variants,
                    product.Attributes.ToDictionary(
                        attribute => attribute.NormalizedKey.ToLowerInvariant(),
                        attribute => (IReadOnlyCollection<string>)new[] { attribute.Value.ToLowerInvariant() },
                        StringComparer.OrdinalIgnoreCase),
                    product.PublishedAtUtc ?? DateTimeOffset.UnixEpoch,
                    0,
                    false,
                    product.Version);
                using var response = await client.PutAsJsonAsync(
                    $"{indexName}/_doc/{product.Id:N}?refresh=wait_for", document, Json, cancellationToken);
                response.EnsureSuccessStatusCode();
            }

            logger.LogInformation("Indexed {ProductCount} seeded Products into OpenSearch index {IndexName}.", products.Count, indexName);
        }
        catch (HttpRequestException error)
        {
            logger.LogWarning(error, "OpenSearch is unavailable during catalog seed; continuing without a search index.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("OpenSearch did not respond during catalog seed; continuing without a search index.");
        }
    }

    private static decimal? TryCurrentPrice(ProductVariant variant, DateTimeOffset now)
    {
        try { return variant.EffectivePrice(now).UnitPrice.Amount; }
        catch (InvalidOperationException) { return null; }
    }

    private sealed record SeedVariant(Guid VariantId, string Sku, decimal? Price, bool IsAvailable);
    private sealed record SeedDocument(
        Guid ProductId,
        string Name,
        string Description,
        string Category,
        string Brand,
        decimal Price,
        decimal Rating,
        bool InStock,
        IReadOnlyCollection<SeedVariant> Variants,
        IReadOnlyDictionary<string, IReadOnlyCollection<string>> Attributes,
        DateTimeOffset PublishedAtUtc,
        long Popularity,
        bool IsDeleted,
        long SourceVersion);
}
