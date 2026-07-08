using ESoft.Contracts;
using ESoft.Orders.Domain;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ESoft.Orders.Application;

public sealed class CreateOrderHandler(
    IOrderRepository orderRepository,
    IPublishEndpoint publishEndpoint,
    ILogger<CreateOrderHandler> logger) : IRequestHandler<CreateOrderCommand, CreateOrderResult>
{
    public async Task<CreateOrderResult> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = Order.Submit(request.CustomerId, request.ShipToAddress, request.Lines);
        await orderRepository.AddAsync(order, cancellationToken);

        await publishEndpoint.Publish(new OrderSubmitted(
            order.Id,
            order.CustomerId,
            order.ShipToAddress,
            order.Lines,
            order.TotalAmount), cancellationToken);

        logger.LogInformation("Order {OrderId} submitted and saga started.", order.Id);
        return new CreateOrderResult(order.Id, order.TotalAmount);
    }
}
