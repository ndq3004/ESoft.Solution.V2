using ESoft.Search.Domain;

namespace ESoft.Search.Infrastructure;

public sealed class InMemoryProductSearchIndex : IProductSearchIndex
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, SearchProduct> _products = new();
    private readonly Dictionary<Guid, long> _sourceVersions = new();

    public Task IndexAsync(SearchProduct product, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
            _products[product.ProductId] = product;

        return Task.CompletedTask;
    }

    public Task UpsertIfNewerAsync(
        SearchProduct product,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_sourceVersions.TryGetValue(product.ProductId, out var currentVersion) &&
                product.SourceVersion <= currentVersion)
                return Task.CompletedTask;

            _products[product.ProductId] = product;
            _sourceVersions[product.ProductId] = product.SourceVersion;
        }

        return Task.CompletedTask;
    }

    public Task RemoveIfNotOlderAsync(
        Guid productId,
        long sourceVersion,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_sourceVersions.TryGetValue(productId, out var currentVersion) &&
                sourceVersion < currentVersion)
                return Task.CompletedTask;

            _products.Remove(productId);
            _sourceVersions[productId] = sourceVersion;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<SearchProduct>> SearchAsync(ProductSearch search, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SearchProduct[] snapshot;
        lock (_gate)
            snapshot = _products.Values.ToArray();

        IEnumerable<SearchProduct> query = snapshot;
        if (!string.IsNullOrWhiteSpace(search.Query))
            query = query.Where(product => product.Name.Contains(search.Query, StringComparison.OrdinalIgnoreCase) || product.Description.Contains(search.Query, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search.Category)) query = query.Where(product => product.Category.Equals(search.Category, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search.Brand)) query = query.Where(product => product.Brand.Equals(search.Brand, StringComparison.OrdinalIgnoreCase));
        if (search.MinimumPrice is not null) query = query.Where(product => product.Price >= search.MinimumPrice);
        if (search.MaximumPrice is not null) query = query.Where(product => product.Price <= search.MaximumPrice);
        if (search.InStock is not null) query = query.Where(product => product.InStock == search.InStock);
        query = search.Sort switch
        {
            ProductSort.PriceAscending => query.OrderBy(product => product.Price),
            ProductSort.PriceDescending => query.OrderByDescending(product => product.Price),
            ProductSort.Rating => query.OrderByDescending(product => product.Rating),
            _ => query.OrderBy(product => product.Name)
        };
        return Task.FromResult<IReadOnlyCollection<SearchProduct>>(query.ToArray());
    }
}
