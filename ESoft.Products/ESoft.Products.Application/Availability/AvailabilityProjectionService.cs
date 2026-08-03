namespace ESoft.Products.Application.Availability;

public sealed record AvailabilityProjectionUpdate(
    Guid VariantId,
    string NormalizedSku,
    string Availability,
    long SourceVersion,
    DateTimeOffset OccurredAtUtc,
    DateTimeOffset ReceivedAtUtc);

public sealed class AvailabilityProjectionService
{
    public AvailabilityProjectionUpdate? Project(
        Guid variantId,
        string sku,
        long sourceVersion,
        bool inStock,
        DateTimeOffset occurredAtUtc,
        DateTimeOffset receivedAtUtc,
        long? storedSourceVersion)
    {
        if (storedSourceVersion is not null && sourceVersion <= storedSourceVersion)
            return null;
        if (variantId == Guid.Empty)
            throw new ArgumentException("Variant ID is required.", nameof(variantId));
        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("SKU is required.", nameof(sku));
        if (sourceVersion <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceVersion));

        return new(
            variantId,
            sku.Trim().ToUpperInvariant(),
            inStock ? "InStock" : "OutOfStock",
            sourceVersion,
            occurredAtUtc.ToUniversalTime(),
            receivedAtUtc.ToUniversalTime());
    }
}

public sealed class CatalogAvailabilityOptions
{
    public const string SectionName = "CatalogAvailability";
    public static readonly TimeSpan MinimumAge = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan MaximumAllowedAge = TimeSpan.FromHours(1);

    public TimeSpan MaximumAge { get; set; } = TimeSpan.FromMinutes(5);
}
