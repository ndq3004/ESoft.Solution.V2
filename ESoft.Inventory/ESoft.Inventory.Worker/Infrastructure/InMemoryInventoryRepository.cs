using System.Collections.Concurrent;
using ESoft.Inventory.Worker.Domain;

namespace ESoft.Inventory.Worker.Infrastructure;

public sealed class InMemoryInventoryRepository : IInventoryRepository
{
    private readonly ConcurrentDictionary<Guid, InventoryReservation> _reservations = new();

    public Task ReserveAsync(
        Guid orderId,
        IReadOnlyCollection<InventoryReservationLine> lines,
        CancellationToken cancellationToken)
    {
        _reservations[orderId] = new InventoryReservation(orderId, lines);
        return Task.CompletedTask;
    }

    public Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken)
    {
        _reservations.TryRemove(orderId, out _);
        return Task.CompletedTask;
    }
}
