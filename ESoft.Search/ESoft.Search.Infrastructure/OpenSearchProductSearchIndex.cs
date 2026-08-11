using System.Net.Http.Json;
using System.Text.Json;
using ESoft.Search.Domain;
using Microsoft.Extensions.Options;

namespace ESoft.Search.Infrastructure;

/// <summary>OpenSearch REST adapter. Search owns this projection; Products remains authoritative.</summary>
public sealed class OpenSearchProductSearchIndex(HttpClient client, IOptions<OpenSearchOptions> options)
    : IProductSearchIndex
{
    private readonly string _index = options.Value.IndexName;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task IndexAsync(SearchProduct product, CancellationToken cancellationToken = default) =>
        PutAsync(product, product.SourceVersion, cancellationToken);

    public async Task UpsertIfNewerAsync(SearchProduct product, CancellationToken cancellationToken = default)
    {
        var document = Document.From(product, false, product.SourceVersion);
        var body = new { script = new { source = "if (ctx._source.sourceVersion >= params.doc.sourceVersion) { ctx.op = 'none' } else { ctx._source = params.doc }", lang = "painless", @params = new { doc = document } }, upsert = document };
        var response = await client.PostAsJsonAsync($"{_index}/_update/{product.ProductId:N}?refresh=wait_for", body, Json, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task RemoveIfNotOlderAsync(Guid productId, long sourceVersion, CancellationToken cancellationToken = default)
    {
        var body = new { script = new { source = "if (ctx._source.sourceVersion > params.version) { ctx.op = 'none' } else { ctx._source.isDeleted = true; ctx._source.sourceVersion = params.version }", lang = "painless", @params = new { version = sourceVersion } }, upsert = new { productId, isDeleted = true, sourceVersion } };
        var response = await client.PostAsJsonAsync($"{_index}/_update/{productId:N}?refresh=wait_for", body, Json, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyCollection<SearchProduct>> SearchAsync(ProductSearch search, CancellationToken cancellationToken = default)
    {
        var page = await SearchAsync(new SearchRequest(search.Query, [search.Category ?? ""], [search.Brand ?? ""], search.MinimumPrice, search.MaximumPrice, null, null, search.InStock, search.Sort, 1, SearchRequest.MaximumPageSize), cancellationToken);
        return page.Items;
    }

    public async Task<SearchPage> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default)
    {
        var filters = new List<object> { new { term = new { isDeleted = false } } };
        if (request.Categories.Count > 0) filters.Add(new { terms = new { category = request.Categories } });
        if (request.Brands.Count > 0) filters.Add(new { terms = new { brand = request.Brands } });
        if (request.InStock is not null) filters.Add(new { term = new { inStock = request.InStock.Value } });
        if (request.MinimumPrice is not null || request.MaximumPrice is not null) filters.Add(new { range = new { price = new { gte = request.MinimumPrice, lte = request.MaximumPrice } } });
        foreach (var (key, values) in request.Attributes)
            filters.Add(new { terms = new Dictionary<string, IReadOnlyCollection<string>> { [$"attributes.{key}"] = values } });
        object query = request.Query is null
            ? new { match_all = new { } }
            : new { multi_match = new { query = request.Query, fields = new[] { "name^3", "description" } } };
        var sort = request.Sort switch
        {
            ProductSort.PriceAscending => new object[] { new Dictionary<string, object> { ["price"] = "asc" }, new Dictionary<string, object> { ["_id"] = "asc" } },
            ProductSort.PriceDescending => new object[] { new Dictionary<string, object> { ["price"] = "desc" }, new Dictionary<string, object> { ["_id"] = "asc" } },
            ProductSort.Rating => new object[] { new Dictionary<string, object> { ["rating"] = "desc" }, new Dictionary<string, object> { ["_id"] = "asc" } },
            ProductSort.Newest => new object[] { new Dictionary<string, object> { ["publishedAtUtc"] = "desc" }, new Dictionary<string, object> { ["_id"] = "asc" } },
            _ => new object[] { new Dictionary<string, object> { ["_score"] = "desc" }, new Dictionary<string, object> { ["_id"] = "asc" } },
        };
        var body = new { from = (request.Page - 1) * request.PageSize, size = request.PageSize, track_total_hits = true, query = new { @bool = new { must = new[] { query }, filter = filters } }, sort };
        var response = await client.PostAsJsonAsync($"{_index}/_search", body, Json, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
        var hits = document.RootElement.GetProperty("hits");
        var total = hits.GetProperty("total").GetProperty("value").GetInt64();
        var items = hits.GetProperty("hits").EnumerateArray().Select(hit => hit.GetProperty("_source").Deserialize<Document>(Json)!.ToProduct()).ToArray();
        return new SearchPage(items, total, request.Page, request.PageSize);
    }

    private async Task PutAsync(SearchProduct product, long version, CancellationToken cancellationToken)
    {
        var response = await client.PutAsJsonAsync($"{_index}/_doc/{product.ProductId:N}?refresh=wait_for", Document.From(product, false, version), Json, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private sealed record Document(
        Guid ProductId,
        string Name,
        string Description,
        string Category,
        string Brand,
        decimal Price,
        decimal Rating,
        bool InStock,
        IReadOnlyCollection<SearchVariantSummary> Variants,
        IReadOnlyDictionary<string, IReadOnlyCollection<string>> Attributes,
        DateTimeOffset PublishedAtUtc,
        long Popularity,
        bool IsDeleted,
        long SourceVersion)
    {
        public static Document From(SearchProduct product, bool isDeleted, long sourceVersion) => new(
            product.ProductId, product.Name, product.Description, product.Category, product.Brand,
            product.Price, product.Rating, product.InStock, product.Variants, product.Attributes,
            product.PublishedAtUtc, product.Popularity, isDeleted, sourceVersion);

        public SearchProduct ToProduct() => new(ProductId, Name, Description, Category, Brand, Price, Rating, InStock, SourceVersion, Variants)
        {
            Attributes = Attributes,
            PublishedAtUtc = PublishedAtUtc,
            Popularity = Popularity,
        };
    }
}
