using ESoft.Contracts;
using ESoft.Shippings.Worker.Application;
using MassTransit;
using MediatR;

namespace ESoft.Shippings.Worker.Consumers;

public sealed class ShipOrderConsumer(
    IMediator mediator,
    IPublishEndpoint publishEndpoint,
    ILogger<ShipOrderConsumer> logger) : IConsumer<ShipOrder>
{
    public async Task Consume(ConsumeContext<ShipOrder> context)
    {
        try
        {
            var result = await mediator.Send(new ShipOrderCommand(
                context.Message.OrderId,
                context.Message.ShipToAddress), context.CancellationToken);

            await publishEndpoint.Publish(new ShipmentCompleted(context.Message.OrderId, result.ShipmentId), context.CancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Shipment failed for order {OrderId}.", context.Message.OrderId);
            await publishEndpoint.Publish(new ShipmentFailed(context.Message.OrderId, ex.Message), context.CancellationToken);
        }
    }
}
