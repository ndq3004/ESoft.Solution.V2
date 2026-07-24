using ESoft.Contracts.Inventory.V1.Commands;
using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Inventory.Worker.Application;
using ESoft.Inventory.Worker.Domain;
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
            var lines = context.Message.Lines.Select(line => new InventoryReservationLine(
                line.ProductId,
                line.Quantity,
                line.UnitPrice,
                line.VariantId,
                line.Sku)).ToArray();
            await mediator.Send(new ReserveInventoryCommand(context.Message.OrderId, lines), context.CancellationToken);
            await publishEndpoint.Publish(new InventoryReserved(
                Guid.NewGuid(),
                context.Message.CorrelationId,
                DateTimeOffset.UtcNow,
                context.Message.OrderId), context.CancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Inventory reservation failed for order {OrderId}.", context.Message.OrderId);
            await publishEndpoint.Publish(new InventoryReservationFailed(
                Guid.NewGuid(),
                context.Message.CorrelationId,
                DateTimeOffset.UtcNow,
                context.Message.OrderId,
                ex.Message), context.CancellationToken);
        }
    }
}
