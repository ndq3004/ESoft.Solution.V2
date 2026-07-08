namespace ESoft.Shippings.Worker.Domain;

public interface IShipmentRepository
{
    Task<Shipment> CreateAsync(Guid orderId, string shipToAddress, CancellationToken cancellationToken);
}
