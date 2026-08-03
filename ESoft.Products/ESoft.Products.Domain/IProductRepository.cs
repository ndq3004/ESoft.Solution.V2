namespace ESoft.Products.Domain;

public interface IProductRepository
{
    Task<Product?> GetAsync(Guid id, bool forUpdate, CancellationToken cancellationToken);
    Task AddAsync(Product product, CancellationToken cancellationToken);
    Task<bool> SkuExistsAsync(
        string normalizedSku,
        Guid? excludingVariantId,
        CancellationToken cancellationToken);
}

// Transitional V1 query surface retained until the public catalog query model replaces it.
public interface ILegacyProductQueryRepository
{
    Task<IReadOnlyCollection<Product>> ListAsync(CancellationToken cancellationToken = default);
    Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken = default);
}
