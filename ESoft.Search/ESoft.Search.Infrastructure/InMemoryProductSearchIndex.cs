using System.Collections.Concurrent;
using ESoft.Search.Domain;

namespace ESoft.Search.Infrastructure;

public sealed class InMemoryProductSearchIndex : IProductSearchIndex
{
    private readonly ConcurrentDictionary<Guid, SearchProduct> _products = new();

    public Task IndexAsync(SearchProduct product, CancellationToken cancellationToken = default)
    {
        _products[product.ProductId] = product;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<SearchProduct>> SearchAsync(ProductSearch search, CancellationToken cancellationToken = default)
    {
        IEnumerable<SearchProduct> query = _products.Values;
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
