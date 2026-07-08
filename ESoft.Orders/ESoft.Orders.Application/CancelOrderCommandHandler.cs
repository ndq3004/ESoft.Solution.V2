using ESoft.Contracts;
using ESoft.Orders.Domain;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ESoft.Orders.Application;

public sealed record CancelOrderCommand(Guid OrderId, string Reason) : IRequest;

public sealed class CancelOrderCommandHandler(
    IOrderRepository orderRepository,
    IPublishEndpoint publishEndpoint,
    ILogger<CancelOrderCommandHandler> logger) : IRequestHandler<CancelOrderCommand>
{
    public async Task Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetAsync(request.OrderId, cancellationToken);
        order?.Cancel();

        logger.LogWarning("Order {OrderId} cancelled. Reason: {Reason}", request.OrderId, request.Reason);
        await publishEndpoint.Publish(new OrderCancelled(request.OrderId), cancellationToken);
    }
}
