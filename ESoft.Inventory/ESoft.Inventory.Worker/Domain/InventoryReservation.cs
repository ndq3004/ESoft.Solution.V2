using ESoft.Contracts;

namespace ESoft.Inventory.Worker.Domain;

public sealed class InventoryReservation
{
    public InventoryReservation(Guid orderId, IEnumerable<OrderLine> lines)
    {
        OrderId = orderId;
        Lines = lines.ToArray();
    }

    public Guid OrderId { get; }

    public IReadOnlyCollection<OrderLine> Lines { get; }
}
