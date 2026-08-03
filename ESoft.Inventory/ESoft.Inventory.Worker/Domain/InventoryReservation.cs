namespace ESoft.Inventory.Worker.Domain;

public enum InventoryReservationStatus { Reserved, Released }
public enum InventoryMovementType { Reserved, Released }

public sealed class InventoryReservation
{
    private readonly List<InventoryReservationLine> _lines = [];
    private InventoryReservation() { }
    public InventoryReservation(Guid orderId, IEnumerable<InventoryReservationLine> lines)
    {
        Id = Guid.NewGuid(); OrderId = orderId; Status = InventoryReservationStatus.Reserved;
        CreatedAtUtc = DateTimeOffset.UtcNow; _lines.AddRange(lines);
    }
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public InventoryReservationStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ReleasedAtUtc { get; private set; }
    public long ConcurrencyVersion { get; private set; } = 1;
    public IReadOnlyCollection<InventoryReservationLine> Lines => _lines;
    public void Release() { if (Status == InventoryReservationStatus.Released) return; Status = InventoryReservationStatus.Released; ReleasedAtUtc = DateTimeOffset.UtcNow; ConcurrencyVersion++; }
}

public sealed class StockItem
{
    private StockItem() { }
    public StockItem(Guid productId, Guid? variantId, string sku, int onHand)
    {
        if (productId == Guid.Empty) throw new ArgumentException("Product ID is required.", nameof(productId));
        if (variantId is null || variantId == Guid.Empty) throw new ArgumentException("Variant ID is required.", nameof(variantId));
        if (string.IsNullOrWhiteSpace(sku)) throw new ArgumentException("SKU is required.", nameof(sku));
        if (onHand < 0) throw new ArgumentOutOfRangeException(nameof(onHand));
        Id = Guid.NewGuid(); ProductId = productId; VariantId = variantId;
        Sku = sku.Trim().ToUpperInvariant(); OnHandQuantity = onHand; UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? VariantId { get; private set; }
    public string Sku { get; private set; } = null!;
    public int OnHandQuantity { get; private set; }
    public int ReservedQuantity { get; private set; }
    public int AvailableToSell => OnHandQuantity - ReservedQuantity;
    public int AvailableQuantity => AvailableToSell;
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long AvailabilityVersion { get; private set; } = 1;
    public long ConcurrencyVersion { get; private set; } = 1;
    public void SetOnHandQuantity(int quantity)
    {
        if (quantity < ReservedQuantity)
            throw new InvalidOperationException("On-hand quantity cannot be less than reserved quantity.");
        if (quantity == OnHandQuantity)
            return;
        OnHandQuantity = quantity;
        Changed();
    }
    public void Reserve(int quantity)
    { if (quantity <= 0 || AvailableToSell < quantity) throw new InvalidOperationException($"Insufficient inventory for SKU '{Sku}'."); ReservedQuantity += quantity; Changed(); }
    public void Release(int quantity)
    { if (quantity <= 0 || ReservedQuantity < quantity) throw new InvalidOperationException($"Cannot release {quantity} units for SKU '{Sku}'."); ReservedQuantity -= quantity; Changed(); }

    private void Changed()
    {
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        AvailabilityVersion++;
        ConcurrencyVersion++;
    }
}

public sealed class InventoryMovement
{
    private InventoryMovement() { }
    public Guid Id { get; private set; }
    public Guid StockItemId { get; private set; }
    public Guid OrderId { get; private set; }
    public InventoryMovementType Type { get; private set; }
    public int Quantity { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public static InventoryMovement Create(Guid stockItemId, Guid orderId, InventoryMovementType type, int quantity) =>
        new() { Id = Guid.NewGuid(), StockItemId = stockItemId, OrderId = orderId, Type = type, Quantity = quantity, OccurredAtUtc = DateTimeOffset.UtcNow };
}
