using ESoft.Contracts;

namespace ESoft.Inventory.Worker.Domain;

public interface IInventoryRepository
{
    Task ReserveAsync(Guid orderId, IReadOnlyCollection<OrderLine> lines, CancellationToken cancellationToken);

    Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken);
}
