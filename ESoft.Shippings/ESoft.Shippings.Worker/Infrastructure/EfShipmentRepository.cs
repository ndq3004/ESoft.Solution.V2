using ESoft.Shippings.Worker.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Shippings.Worker.Infrastructure;

public sealed class EfShipmentRepository(ShippingDbContext db) : IShipmentRepository
{
    public async Task<Shipment> CreateAsync(Guid orderId, string shipToAddress, CancellationToken cancellationToken)
    {
        var existing = await db.Shipments.SingleOrDefaultAsync(x => x.OrderId == orderId, cancellationToken);
        if (existing is not null) return existing;
        if (string.IsNullOrWhiteSpace(shipToAddress)) throw new InvalidOperationException("Shipping address is required.");
        var shipment = new Shipment(orderId, shipToAddress);
        db.Shipments.Add(shipment);
        await db.SaveChangesAsync(cancellationToken);
        return shipment;
    }
}
