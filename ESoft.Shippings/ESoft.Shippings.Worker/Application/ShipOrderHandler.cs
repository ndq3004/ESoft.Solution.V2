using ESoft.Shippings.Worker.Domain;
using MediatR;

namespace ESoft.Shippings.Worker.Application;

public sealed class ShipOrderHandler(
    IShipmentRepository shipmentRepository,
    IShippingCarrierAdapter carrierAdapter,
    ILogger<ShipOrderHandler> logger) : IRequestHandler<ShipOrderCommand, ShipOrderResult>
{
    public async Task<ShipOrderResult> Handle(ShipOrderCommand request, CancellationToken cancellationToken)
    {
        await carrierAdapter.CreateShipmentAsync(request.ShipToAddress, cancellationToken);
        var shipment = await shipmentRepository.CreateAsync(request.OrderId, request.ShipToAddress, cancellationToken);
        logger.LogInformation("Created shipment {ShipmentId} for order {OrderId}.", shipment.Id, request.OrderId);
        return new ShipOrderResult(shipment.Id);
    }
}
