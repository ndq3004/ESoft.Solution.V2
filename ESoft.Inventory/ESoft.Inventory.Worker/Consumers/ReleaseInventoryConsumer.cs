using ESoft.Contracts.Inventory.V1.Commands;
using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Inventory.Worker.Application;
using ESoft.Inventory.Worker.Infrastructure;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Inventory.Worker.Consumers;

public sealed class ReleaseInventoryConsumer(
    IMediator mediator,
    InventoryDbContext dbContext) : IConsumer<ReleaseInventory>
{
    public async Task Consume(ConsumeContext<ReleaseInventory> context)
    {
        var variantIds = await dbContext.Reservations
            .Where(reservation => reservation.OrderId == context.Message.OrderId)
            .SelectMany(reservation => reservation.Lines)
            .Select(line => line.VariantId)
            .Distinct()
            .ToArrayAsync(context.CancellationToken);
        await mediator.Send(new ReleaseInventoryCommand(context.Message.OrderId), context.CancellationToken);
        var changedStock = await dbContext.StockItems
            .Where(stock => variantIds.Contains(stock.VariantId))
            .ToArrayAsync(context.CancellationToken);
        foreach (var stock in changedStock)
            await AvailabilityPublisher.PublishAsync(context, stock, context.Message.CorrelationId);
        await context.Publish(new InventoryReleased(
            Guid.NewGuid(),
            context.Message.CorrelationId,
            DateTimeOffset.UtcNow,
            context.Message.OrderId), context.CancellationToken);
    }
}
