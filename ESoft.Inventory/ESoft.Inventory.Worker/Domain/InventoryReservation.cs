namespace ESoft.Inventory.Worker.Domain;

public sealed class InventoryReservation
{
    public InventoryReservation(Guid orderId, IEnumerable<InventoryReservationLine> lines)
    {
        OrderId = orderId;
        Lines = lines.ToArray();
    }

    public Guid OrderId { get; }

    public IReadOnlyCollection<InventoryReservationLine> Lines { get; }
}
