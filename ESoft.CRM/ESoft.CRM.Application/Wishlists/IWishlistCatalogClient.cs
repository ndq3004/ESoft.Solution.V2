namespace ESoft.CRM.Application.Wishlists;

public interface IWishlistCatalogClient
{
    Task<IReadOnlyDictionary<Guid, WishlistVariantSnapshot>> GetVariantSnapshotsAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken);
}

public sealed record WishlistVariantSnapshot(
    Guid ProductId,
    Guid VariantId,
    string ProductName,
    string Sku,
    decimal? UnitPrice,
    string? Currency,
    Guid? PriceVersion,
    string Availability,
    DateTimeOffset? AvailabilityAsOfUtc,
    bool IsSellable,
    DateTimeOffset CalculatedAtUtc);

public sealed class WishlistCatalogUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
