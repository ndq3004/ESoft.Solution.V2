namespace ESoft.Products.Domain;

public sealed record Product(Guid Id, string Sku, string Name, string Description, string Category, string Brand, decimal Price, string Currency, decimal Rating, bool IsActive, bool InStock);

public interface IProductRepository
{
    Task<IReadOnlyCollection<Product>> ListAsync(CancellationToken cancellationToken = default);
    Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken = default);
}
