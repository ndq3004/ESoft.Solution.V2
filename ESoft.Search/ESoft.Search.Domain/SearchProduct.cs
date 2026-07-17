namespace ESoft.Search.Domain;

public sealed record SearchProduct(Guid ProductId, string Name, string Description, string Category, string Brand, decimal Price, decimal Rating, bool InStock);

public sealed record ProductSearch(string? Query, string? Category, string? Brand, decimal? MinimumPrice, decimal? MaximumPrice, bool? InStock, ProductSort Sort = ProductSort.Relevance);

public enum ProductSort { Relevance, PriceAscending, PriceDescending, Rating, Newest }

public interface IProductSearchIndex
{
    Task IndexAsync(SearchProduct product, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<SearchProduct>> SearchAsync(ProductSearch search, CancellationToken cancellationToken = default);
}
