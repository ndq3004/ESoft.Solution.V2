using ESoft.Contracts.Inventory.V1.Commands;
using ESoft.Contracts.Inventory.V1.Events;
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
        await publishEndpoint.Publish(new InventoryReleased(
            Guid.NewGuid(),
            context.Message.CorrelationId,
            DateTimeOffset.UtcNow,
            context.Message.OrderId), context.CancellationToken);
    }
}
