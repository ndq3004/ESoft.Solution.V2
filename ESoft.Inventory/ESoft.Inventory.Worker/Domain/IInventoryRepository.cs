namespace ESoft.Inventory.Worker.Domain;

public interface IInventoryRepository
{
    Task ReserveAsync(
        Guid orderId,
        IReadOnlyCollection<InventoryReservationLine> lines,
        CancellationToken cancellationToken);

    Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken);
}
