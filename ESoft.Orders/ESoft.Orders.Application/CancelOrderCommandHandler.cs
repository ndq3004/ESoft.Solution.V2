using ESoft.Orders.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ESoft.Orders.Application;

public sealed record CancelOrderCommand(Guid OrderId, string Reason) : IRequest;

public sealed class CancelOrderCommandHandler(
    IOrderRepository orderRepository,
    IOrderUnitOfWork unitOfWork,
    IPromotionPricingProvider promotions,
    IOrderIntegrationEventPublisher integrationEventPublisher,
    ILogger<CancelOrderCommandHandler> logger) : IRequestHandler<CancelOrderCommand>
{
    public async Task Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetAsync(request.OrderId, cancellationToken);
        if (order is null) throw new KeyNotFoundException($"Order '{request.OrderId}' was not found.");
        order.Cancel();
        await orderRepository.UpdateAsync(order, cancellationToken);

        await integrationEventPublisher.PublishCancelledAsync(request.OrderId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        foreach (var promotion in order.AppliedPromotions)
            await promotions.ReleaseAsync(promotion.PromotionId, order.CustomerId, order.Id, cancellationToken);
        logger.LogWarning("Order {OrderId} cancelled. Reason: {Reason}", request.OrderId, request.Reason);
    }
}
