using ESoft.Orders.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ESoft.Orders.Application;

public sealed class CreateOrderHandler(
    IOrderRepository orderRepository,
    IOrderIntegrationEventPublisher integrationEventPublisher,
    ILogger<CreateOrderHandler> logger) : IRequestHandler<CreateOrderCommand, CreateOrderResult>
{
    public async Task<CreateOrderResult> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = Order.Submit(request.CustomerId, request.ShipToAddress, request.Lines);
        await orderRepository.AddAsync(order, cancellationToken);

        await integrationEventPublisher.PublishSubmittedAsync(
            order, request.ActorId, request.ActorType, cancellationToken);

        logger.LogInformation("Order {OrderId} submitted and saga started.", order.Id);
        return new CreateOrderResult(order.Id, order.TotalAmount);
    }
}
