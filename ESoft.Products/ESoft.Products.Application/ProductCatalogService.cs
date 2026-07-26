using ESoft.Products.Domain;

namespace ESoft.Products.Application;

public sealed class ProductCatalogService(IProductRepository repository)
{
    public Task<IReadOnlyCollection<Product>> ListAsync(CancellationToken cancellationToken = default) => repository.ListAsync(cancellationToken);
    public Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken = default) => repository.FindAsync(id, cancellationToken);
    public async Task<ProductQuote?> QuoteAsync(Guid productId, Guid? variantId, DateTimeOffset atUtc, CancellationToken cancellationToken = default)
    {
        var product = await repository.FindAsync(productId, cancellationToken);
        return product?.Quote(variantId, atUtc);
    }
}
