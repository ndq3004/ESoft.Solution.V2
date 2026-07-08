using ESoft.Contracts;
using ESoft.Inventory.Worker.Application;
using MassTransit;
using MediatR;

namespace ESoft.Inventory.Worker.Consumers;

public sealed class ReserveInventoryConsumer(
    IMediator mediator,
    IPublishEndpoint publishEndpoint,
    ILogger<ReserveInventoryConsumer> logger) : IConsumer<ReserveInventory>
{
    public async Task Consume(ConsumeContext<ReserveInventory> context)
    {
        try
        {
            await mediator.Send(new ReserveInventoryCommand(context.Message.OrderId, context.Message.Lines), context.CancellationToken);
            await publishEndpoint.Publish(new InventoryReserved(context.Message.OrderId), context.CancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Inventory reservation failed for order {OrderId}.", context.Message.OrderId);
            await publishEndpoint.Publish(new InventoryReservationFailed(context.Message.OrderId, ex.Message), context.CancellationToken);
        }
    }
}
