using System.Collections.Concurrent;
using ESoft.Shippings.Worker.Domain;

namespace ESoft.Shippings.Worker.Infrastructure;

public sealed class InMemoryShipmentRepository : IShipmentRepository
{
    private readonly ConcurrentDictionary<Guid, Shipment> _shipments = new();

    public Task<Shipment> CreateAsync(Guid orderId, string shipToAddress, CancellationToken cancellationToken)
    {
        if (shipToAddress.Contains("fail", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Shipment carrier rejected the order.");
        }

        var shipment = new Shipment(orderId, shipToAddress);
        _shipments[shipment.Id] = shipment;
        return Task.FromResult(shipment);
    }
}
