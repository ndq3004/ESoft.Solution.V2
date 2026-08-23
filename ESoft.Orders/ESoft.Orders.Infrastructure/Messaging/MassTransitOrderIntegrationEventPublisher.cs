using ESoft.Contracts.Common.V1;
using ESoft.Contracts.Orders.V1.Events;
using ESoft.Orders.Application;
using ESoft.Orders.Domain;
using MassTransit;

namespace ESoft.Orders.Infrastructure.Messaging;

public sealed class MassTransitOrderIntegrationEventPublisher(IPublishEndpoint publishEndpoint)
    : IOrderIntegrationEventPublisher
{
    public Task PublishSubmittedAsync(
        Order order,
        Guid? actorId,
        string actorType,
        CancellationToken cancellationToken)
    {
        var message = new OrderSubmitted(
            MessageIdentity.Create(order.Id, "order-submitted"),
            order.Id,
            DateTimeOffset.UtcNow,
            order.Id,
            order.CustomerId,
            order.ShipToAddress,
            order.Lines.Select(line => new ESoft.Contracts.Common.V1.OrderLine(
                line.ProductId,
                line.Quantity,
                line.UnitPrice,
                line.VariantId,
                line.Sku,
                line.DisplayName,
                line.Currency,
                line.Discount,
                line.Tax)).ToArray(),
            order.TotalAmount,
            order.Currency,
            actorId is { } trustedActorId
                ? new MessageActor(trustedActorId, actorType, order.CustomerId)
                : null,
            order.AppliedPromotions.Select(x => new ESoft.Contracts.Orders.V1.Events.AppliedPromotionSnapshot(x.PromotionId, x.Code, x.PromotionVersion, x.DiscountAmount, x.Currency, x.CalculatedAtUtc)).ToArray());

        return publishEndpoint.Publish(message, cancellationToken);
    }

    public Task PublishCancelledAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var message = new OrderCancelled(
            MessageIdentity.Create(orderId, "order-cancelled"),
            orderId,
            DateTimeOffset.UtcNow,
            orderId);

        return publishEndpoint.Publish(message, cancellationToken);
    }
}
