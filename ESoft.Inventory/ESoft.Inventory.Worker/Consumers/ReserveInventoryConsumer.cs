using ESoft.Contracts.Common.V1;
using ESoft.Contracts.Inventory.V1.Commands;
using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Inventory.Worker.Application;
using ESoft.Inventory.Worker.Domain;
using ESoft.Inventory.Worker.Infrastructure;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Inventory.Worker.Consumers;

public sealed class ReserveInventoryConsumer(
    IMediator mediator,
    InventoryDbContext dbContext,
    ILogger<ReserveInventoryConsumer> logger) : IConsumer<ReserveInventory>
{
    public async Task Consume(ConsumeContext<ReserveInventory> context)
    {
        InventoryReservationLine[] lines;
        try
        {
            lines = context.Message.Lines.Select(line => new InventoryReservationLine(
                line.ProductId,
                line.Quantity,
                line.UnitPrice,
                line.VariantId,
                line.Sku)).ToArray();
            await mediator.Send(new ReserveInventoryCommand(context.Message.OrderId, lines), context.CancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            logger.LogError(ex, "Inventory reservation failed for order {OrderId}.", context.Message.OrderId);
            await context.Publish(new InventoryReservationFailed(
                MessageIdentity.Create(context.Message.OrderId, "inventory-reservation-failed"),
                context.Message.CorrelationId,
                DateTimeOffset.UtcNow,
                context.Message.OrderId,
                ex.Message), context.CancellationToken);
            return;
        }

        var variantIds = lines.Select(line => line.VariantId).Distinct().ToArray();
        var changedStock = await dbContext.StockItems
            .Where(stock => variantIds.Contains(stock.VariantId))
            .ToArrayAsync(context.CancellationToken);
        foreach (var stock in changedStock)
            await AvailabilityPublisher.PublishAsync(context, stock, context.Message.CorrelationId);
        await context.Publish(new InventoryReserved(
            MessageIdentity.Create(context.Message.OrderId, "inventory-reserved"),
            context.Message.CorrelationId,
            DateTimeOffset.UtcNow,
            context.Message.OrderId), context.CancellationToken);
    }
}

internal static class AvailabilityPublisher
{
    public static Task PublishAsync<T>(ConsumeContext<T> context, StockItem stock, Guid correlationId)
        where T : class
    {
        var variantId = stock.VariantId
            ?? throw new InvalidOperationException($"Stock item '{stock.Id}' has no variant identity.");
        var messageId = MessageIdentity.Create(variantId, $"availability:{stock.AvailabilityVersion}");
        var message = new VariantAvailabilityChanged(
            messageId,
            correlationId,
            stock.ProductId,
            variantId,
            stock.Sku,
            stock.AvailabilityVersion,
            stock.AvailableToSell > 0,
            stock.UpdatedAtUtc);
        return context.Publish(
            message,
            send =>
            {
                send.MessageId = messageId;
                send.CorrelationId = message.CorrelationId;
            },
            context.CancellationToken);
    }
}
