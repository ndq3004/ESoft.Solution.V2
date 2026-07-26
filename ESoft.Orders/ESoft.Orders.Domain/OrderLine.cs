namespace ESoft.Orders.Domain;

public sealed class OrderLine
{
    private OrderLine() { }

    public OrderLine(Guid productId, int quantity, decimal unitPrice, Guid? variantId = null,
        string? sku = null, string? displayName = null, string currency = "USD",
        decimal discount = 0, decimal tax = 0, Guid? priceVersion = null,
        DateTimeOffset? priceCalculatedAtUtc = null)
    {
        Id = Guid.NewGuid();
        ProductId = productId;
        VariantId = variantId;
        Sku = string.IsNullOrWhiteSpace(sku) ? productId.ToString("N") : sku;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? Sku : displayName;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Currency = currency.ToUpperInvariant();
        Discount = discount;
        Tax = tax;
        PriceVersion = priceVersion;
        PriceCalculatedAtUtc = priceCalculatedAtUtc ?? DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? VariantId { get; private set; }
    public string Sku { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public string Currency { get; private set; } = null!;
    public decimal Discount { get; private set; }
    public decimal Tax { get; private set; }
    public Guid? PriceVersion { get; private set; }
    public DateTimeOffset PriceCalculatedAtUtc { get; private set; }
    public decimal LineTotal => Quantity * UnitPrice - Discount + Tax;
}
