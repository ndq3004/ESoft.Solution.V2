namespace ESoft.Search.Domain;

public sealed record SearchVariantSummary(
    Guid VariantId,
    string Sku,
    decimal? Price,
    bool IsAvailable);

public sealed record SearchProduct(
    Guid ProductId,
    string Name,
    string Description,
    string Category,
    string Brand,
    decimal Price,
    decimal Rating,
    bool InStock,
    long SourceVersion,
    IReadOnlyCollection<SearchVariantSummary> Variants)
{
    public IReadOnlyDictionary<string, IReadOnlyCollection<string>> Attributes { get; init; } =
        new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase);

    public DateTimeOffset PublishedAtUtc { get; init; }

    public long Popularity { get; init; }
    public SearchProduct(
        Guid productId,
        string name,
        string description,
        string category,
        string brand,
        decimal price,
        decimal rating,
        bool inStock)
        : this(productId, name, description, category, brand, price, rating, inStock, 0, [])
    {
    }
}

public sealed record ProductSearch(string? Query, string? Category, string? Brand, decimal? MinimumPrice, decimal? MaximumPrice, bool? InStock, ProductSort Sort = ProductSort.Relevance);

public enum ProductSort { Relevance, PriceAscending, PriceDescending, Rating, Newest }

public sealed record SearchPage(
    IReadOnlyCollection<SearchProduct> Items,
    long Total,
    int Page,
    int PageSize);

public interface IProductSearchIndex
{
    Task IndexAsync(SearchProduct product, CancellationToken cancellationToken = default);
    Task UpsertIfNewerAsync(SearchProduct product, CancellationToken cancellationToken = default);
    Task RemoveIfNotOlderAsync(Guid productId, long sourceVersion, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<SearchProduct>> SearchAsync(ProductSearch search, CancellationToken cancellationToken = default);
    Task<SearchPage> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default);
}
