using ESoft.Products.Domain;

namespace ESoft.Products.Application;

public sealed class ProductCatalogService(IProductRepository repository)
{
    public Task<IReadOnlyCollection<Product>> ListAsync(CancellationToken cancellationToken = default) => repository.ListAsync(cancellationToken);
    public Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken = default) => repository.FindAsync(id, cancellationToken);
}
