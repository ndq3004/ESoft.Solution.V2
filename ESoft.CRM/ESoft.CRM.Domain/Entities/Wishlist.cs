namespace ESoft.CRM.Domain.Entities;

public sealed class Wishlist : BaseEntity
{
    public const int MaxNameLength = 80;
    private readonly List<WishlistItem> _items = [];

    private Wishlist() { }

    private Wishlist(Guid customerId, string name, bool isDefault)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
        IsDefault = isDefault;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        Rename(name);
    }

    public override Guid Id { get; set; }
    public Guid CustomerId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public bool IsDefault { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }
    public ICollection<WishlistItem> Items => _items;

    public static Wishlist Create(Guid customerId, string name, bool isDefault = false)
    {
        if (customerId == Guid.Empty) throw new ArgumentException("Customer id is required.", nameof(customerId));
        return new Wishlist(customerId, name, isDefault);
    }

    public void Rename(string name)
    {
        var normalized = NormalizeName(name);
        Name = name.Trim();
        NormalizedName = normalized;
        Touch();
    }

    public WishlistItem AddOrUpdateItem(Guid productId, Guid variantId, int desiredQuantity, bool priceDropAlertEnabled, bool backInStockAlertEnabled)
    {
        var existing = _items.SingleOrDefault(x => x.VariantId == variantId);
        if (existing is not null)
        {
            if (existing.ProductId != productId) throw new InvalidOperationException("The variant is already saved with a different product id.");
            existing.Update(desiredQuantity, priceDropAlertEnabled, backInStockAlertEnabled);
            Touch();
            return existing;
        }

        var item = WishlistItem.Create(Id, productId, variantId, desiredQuantity, priceDropAlertEnabled, backInStockAlertEnabled);
        _items.Add(item);
        Touch();
        return item;
    }

    public bool RemoveItem(Guid itemId)
    {
        var item = _items.SingleOrDefault(x => x.Id == itemId);
        if (item is null) return false;
        _items.Remove(item);
        Touch();
        return true;
    }

    public void MakeDefault() { IsDefault = true; Touch(); }
    public void ClearDefault() { IsDefault = false; Touch(); }

    public static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
            throw new ArgumentException($"Wishlist name must contain 1 to {MaxNameLength} characters.", nameof(name));
        return name.Trim().ToUpperInvariant();
    }

    private void Touch()
    {
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Version++;
    }
}
