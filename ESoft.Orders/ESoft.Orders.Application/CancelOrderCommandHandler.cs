using ESoft.Orders.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ESoft.Orders.Application;

public sealed record CancelOrderCommand(Guid OrderId, string Reason) : IRequest;

public sealed class CancelOrderCommandHandler(
    IOrderRepository orderRepository,
    IOrderUnitOfWork unitOfWork,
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
        logger.LogWarning("Order {OrderId} cancelled. Reason: {Reason}", request.OrderId, request.Reason);
    }
}
