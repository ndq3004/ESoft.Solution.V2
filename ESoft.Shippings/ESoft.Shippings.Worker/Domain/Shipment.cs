namespace ESoft.Shippings.Worker.Domain;

public sealed class Shipment
{
    public Shipment(Guid orderId, string shipToAddress)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        ShipToAddress = shipToAddress;
    }

    public Guid Id { get; }

    public Guid OrderId { get; }

    public string ShipToAddress { get; }
}
