using System.Net.Http.Json;
using System.Text.Json;
using ESoft.Search.Application;
using ESoft.Search.Domain;

namespace ESoft.Search.Infrastructure;

public sealed class HttpCatalogRebuildSource(HttpClient client) : ICatalogRebuildSource
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<CatalogRebuildPage> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var response = await client.GetFromJsonAsync<PageDto>($"api/v1/internal/catalog/search-rebuild?page={page}&pageSize={pageSize}", Json, cancellationToken)
            ?? throw new InvalidOperationException("Products rebuild endpoint returned no response.");
        return new CatalogRebuildPage(response.Items.Select(item => new CatalogRebuildItem(item.ProductId, item.SourceVersion, item.PublishedAtUtc)).ToArray(), response.Page, response.PageSize, response.Total);
    }

    public async Task<SearchProduct?> GetProductAsync(Guid productId, long sourceVersion, DateTimeOffset publishedAtUtc, CancellationToken cancellationToken = default)
    {
        var response = await client.GetAsync($"api/v2/products/{productId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
        var root = json.RootElement;
        var variants = root.GetProperty("variants").EnumerateArray().Select(variant => new SearchVariantSummary(
            variant.GetProperty("id").GetGuid(), variant.GetProperty("sku").GetString()!,
            variant.TryGetProperty("unitPrice", out var price) && price.ValueKind != JsonValueKind.Null ? price.GetDecimal() : null,
            variant.TryGetProperty("isSellable", out var sellable) && sellable.GetBoolean())).ToArray();
        var prices = variants.Where(variant => variant.IsAvailable && variant.Price is not null).Select(variant => variant.Price!.Value).ToArray();
        var attributes = root.GetProperty("attributes").EnumerateObject().ToDictionary(
            property => property.Name.ToLowerInvariant(),
            property => (IReadOnlyCollection<string>)new[] { property.Value.GetString()!.ToLowerInvariant() },
            StringComparer.OrdinalIgnoreCase);
        var category = root.GetProperty("categories").EnumerateArray().FirstOrDefault().GetProperty("displayName").GetString() ?? string.Empty;
        var brand = root.TryGetProperty("brand", out var brandElement) && brandElement.ValueKind != JsonValueKind.Null
            ? brandElement.GetProperty("displayName").GetString() ?? string.Empty : string.Empty;
        return new SearchProduct(productId, root.GetProperty("name").GetString()!, root.GetProperty("description").GetString()!, category, brand,
            prices.Length == 0 ? 0m : prices.Min(), root.GetProperty("rating").GetDecimal(), variants.Any(variant => variant.IsAvailable), sourceVersion, variants)
        { Attributes = attributes, PublishedAtUtc = publishedAtUtc };
    }

    private sealed record PageDto(IReadOnlyCollection<ItemDto> Items, int Page, int PageSize, int Total);
    private sealed record ItemDto(Guid ProductId, long SourceVersion, DateTimeOffset PublishedAtUtc);
}
