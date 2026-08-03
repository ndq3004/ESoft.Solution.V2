namespace ESoft.Products.Application.Products;

public sealed record ProductCommandReceiptSnapshot(
    string RequestFingerprint,
    Guid ProductId,
    long AggregateVersion);

public interface IProductCommandReceiptStore
{
    Task<ProductCommandReceiptSnapshot?> FindAsync(
        string commandType,
        string normalizedKey,
        CancellationToken cancellationToken);

    Task AddAsync(
        string commandType,
        string normalizedKey,
        string requestFingerprint,
        Guid productId,
        long aggregateVersion,
        DateTimeOffset createdAtUtc,
        CancellationToken cancellationToken);

    Task<ProductCommandReceiptSnapshot?> ResolveAfterUniqueConflictAsync(
        string commandType,
        string normalizedKey,
        CancellationToken cancellationToken);
}

public sealed class CatalogCommandReceiptUniqueException(Exception innerException)
    : InvalidOperationException("A catalog command receipt already exists.", innerException);
