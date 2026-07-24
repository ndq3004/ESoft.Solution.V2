namespace ESoft.Inventory.Worker.Domain;

public sealed class InventoryReservationLine
{
    private InventoryReservationLine() { }
    public InventoryReservationLine(Guid productId, int quantity, decimal unitPrice, Guid? variantId = null, string? sku = null)
    {
        Id = Guid.NewGuid(); ProductId = productId; VariantId = variantId;
        Sku = string.IsNullOrWhiteSpace(sku) ? productId.ToString("N") : sku;
        Quantity = quantity; UnitPrice = unitPrice;
    }
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? VariantId { get; private set; }
    public string Sku { get; private set; } = null!;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
}
