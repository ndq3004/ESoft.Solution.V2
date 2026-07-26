namespace ESoft.Inventory.Worker.Domain;

public sealed class InventoryReservationLine
{
    private InventoryReservationLine() { }
    public InventoryReservationLine(Guid productId, int quantity, decimal unitPrice, Guid? variantId = null, string? sku = null)
    {
        if (productId == Guid.Empty) throw new ArgumentException("Product ID is required.", nameof(productId));
        if (variantId is null || variantId == Guid.Empty) throw new ArgumentException("Variant ID is required.", nameof(variantId));
        if (string.IsNullOrWhiteSpace(sku)) throw new ArgumentException("SKU is required.", nameof(sku));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        Id = Guid.NewGuid(); ProductId = productId; VariantId = variantId;
        Sku = sku.Trim().ToUpperInvariant();
        Quantity = quantity; UnitPrice = unitPrice;
    }
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? VariantId { get; private set; }
    public string Sku { get; private set; } = null!;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
}
