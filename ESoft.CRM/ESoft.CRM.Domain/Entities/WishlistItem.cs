namespace ESoft.CRM.Domain.Entities;

public sealed class WishlistItem : BaseEntity
{
    private WishlistItem() { }

    private WishlistItem(Guid wishlistId, Guid productId, Guid variantId, int desiredQuantity, bool priceDropAlertEnabled, bool backInStockAlertEnabled)
    {
        Id = Guid.NewGuid();
        WishlistId = wishlistId;
        ProductId = productId;
        VariantId = variantId;
        SavedAtUtc = DateTimeOffset.UtcNow;
        Update(desiredQuantity, priceDropAlertEnabled, backInStockAlertEnabled);
    }

    public override Guid Id { get; set; }
    public Guid WishlistId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid VariantId { get; private set; }
    public int DesiredQuantity { get; private set; }
    public bool PriceDropAlertEnabled { get; private set; }
    public bool BackInStockAlertEnabled { get; private set; }
    public DateTimeOffset SavedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }
    public decimal? LastObservedUnitPrice { get; private set; }
    public string? LastObservedCurrency { get; private set; }
    public long? LastPriceSourceVersion { get; private set; }
    public bool? LastObservedInStock { get; private set; }
    public long? LastAvailabilitySourceVersion { get; private set; }

    internal static WishlistItem Create(Guid wishlistId, Guid productId, Guid variantId, int desiredQuantity, bool priceDropAlertEnabled, bool backInStockAlertEnabled)
    {
        if (wishlistId == Guid.Empty) throw new ArgumentException("Wishlist id is required.", nameof(wishlistId));
        if (productId == Guid.Empty) throw new ArgumentException("Product id is required.", nameof(productId));
        if (variantId == Guid.Empty) throw new ArgumentException("Variant id is required.", nameof(variantId));
        return new WishlistItem(wishlistId, productId, variantId, desiredQuantity, priceDropAlertEnabled, backInStockAlertEnabled);
    }

    public bool ObservePrice(decimal amount, string currency, long sourceVersion)
    {
        if (LastPriceSourceVersion is { } version && sourceVersion <= version) return false;
        var dropped = LastObservedUnitPrice is { } previous && string.Equals(LastObservedCurrency, currency, StringComparison.OrdinalIgnoreCase) && amount < previous;
        LastObservedUnitPrice = amount; LastObservedCurrency = currency.Trim().ToUpperInvariant(); LastPriceSourceVersion = sourceVersion;
        UpdatedAtUtc = DateTimeOffset.UtcNow; Version++; return dropped;
    }

    public bool ObserveAvailability(bool inStock, long sourceVersion)
    {
        if (LastAvailabilitySourceVersion is { } version && sourceVersion <= version) return false;
        var backInStock = LastObservedInStock == false && inStock;
        LastObservedInStock = inStock; LastAvailabilitySourceVersion = sourceVersion;
        UpdatedAtUtc = DateTimeOffset.UtcNow; Version++; return backInStock;
    }

    internal void Update(int desiredQuantity, bool priceDropAlertEnabled, bool backInStockAlertEnabled)
    {
        if (desiredQuantity is < 1 or > 99) throw new ArgumentOutOfRangeException(nameof(desiredQuantity), "Desired quantity must be between 1 and 99.");
        DesiredQuantity = desiredQuantity;
        PriceDropAlertEnabled = priceDropAlertEnabled;
        BackInStockAlertEnabled = backInStockAlertEnabled;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Version++;
    }
}
