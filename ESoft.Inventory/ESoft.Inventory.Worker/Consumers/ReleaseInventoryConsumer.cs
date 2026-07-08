using ESoft.Contracts;
using ESoft.Inventory.Worker.Application;
using MassTransit;
using MediatR;

namespace ESoft.Inventory.Worker.Consumers;

public sealed class ReleaseInventoryConsumer(
    IMediator mediator,
    IPublishEndpoint publishEndpoint) : IConsumer<ReleaseInventory>
{
    public async Task Consume(ConsumeContext<ReleaseInventory> context)
    {
        await mediator.Send(new ReleaseInventoryCommand(context.Message.OrderId), context.CancellationToken);
        await publishEndpoint.Publish(new InventoryReleased(context.Message.OrderId), context.CancellationToken);
    }
}
