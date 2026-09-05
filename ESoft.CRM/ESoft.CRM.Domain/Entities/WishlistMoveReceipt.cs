namespace ESoft.CRM.Domain.Entities;

public sealed class WishlistMoveReceipt : BaseEntity
{
    public const int MaxIdempotencyKeyLength = 128;
    private WishlistMoveReceipt() { }
    private WishlistMoveReceipt(Guid customerId, string idempotencyKey, Guid wishlistId, Guid wishlistItemId,
        Guid productId, Guid variantId, int quantity, string productName, string sku, decimal unitPrice,
        string currency, Guid priceVersion, DateTimeOffset quotedAtUtc, decimal cartSubtotal)
    {
        Id = Guid.NewGuid(); CustomerId = customerId; IdempotencyKey = NormalizeKey(idempotencyKey);
        WishlistId = wishlistId; WishlistItemId = wishlistItemId; ProductId = productId; VariantId = variantId;
        Quantity = quantity; ProductName = productName; Sku = sku; UnitPrice = unitPrice; Currency = currency;
        PriceVersion = priceVersion; QuotedAtUtc = quotedAtUtc; CartSubtotal = cartSubtotal; CompletedAtUtc = DateTimeOffset.UtcNow;
    }
    public override Guid Id { get; set; }
    public Guid CustomerId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public Guid WishlistId { get; private set; }
    public Guid WishlistItemId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid VariantId { get; private set; }
    public int Quantity { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public string Sku { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public Guid PriceVersion { get; private set; }
    public DateTimeOffset QuotedAtUtc { get; private set; }
    public decimal CartSubtotal { get; private set; }
    public DateTimeOffset CompletedAtUtc { get; private set; }
    public static WishlistMoveReceipt Create(Guid customerId, string idempotencyKey, Guid wishlistId,
        Guid wishlistItemId, Guid productId, Guid variantId, int quantity, string productName, string sku,
        decimal unitPrice, string currency, Guid priceVersion, DateTimeOffset quotedAtUtc, decimal cartSubtotal) =>
        new(customerId, idempotencyKey, wishlistId, wishlistItemId, productId, variantId, quantity, productName,
            sku, unitPrice, currency, priceVersion, quotedAtUtc, cartSubtotal);
    public bool Matches(Guid wishlistId, Guid wishlistItemId) => WishlistId == wishlistId && WishlistItemId == wishlistItemId;
    public static string NormalizeKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Trim().Length > MaxIdempotencyKeyLength)
            throw new ArgumentException($"Idempotency key must contain 1 to {MaxIdempotencyKeyLength} characters.", nameof(key));
        return key.Trim();
    }
}
