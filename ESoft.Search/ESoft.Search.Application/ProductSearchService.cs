using ESoft.Search.Domain;

namespace ESoft.Search.Application;

public sealed class ProductSearchService(IProductSearchIndex index)
{
    public Task IndexAsync(SearchProduct product, CancellationToken cancellationToken = default)
    {
        if (product.ProductId == Guid.Empty) throw new ArgumentException("Product ID is required.", nameof(product));
        if (string.IsNullOrWhiteSpace(product.Name)) throw new ArgumentException("Product name is required.", nameof(product));
        if (product.Price < 0) throw new ArgumentOutOfRangeException(nameof(product));
        return index.IndexAsync(product, cancellationToken);
    }

    public Task<IReadOnlyCollection<SearchProduct>> SearchAsync(ProductSearch search, CancellationToken cancellationToken = default) =>
        index.SearchAsync(search, cancellationToken);

    public Task<SearchPage> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default) =>
        index.SearchAsync(request, cancellationToken);
}
