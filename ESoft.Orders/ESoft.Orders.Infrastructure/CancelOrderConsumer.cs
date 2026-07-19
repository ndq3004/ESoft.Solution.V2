using ESoft.Contracts.Orders.V1.Commands;
using ESoft.Orders.Application;
using MassTransit;
using MediatR;

namespace ESoft.Orders.Infrastructure.Consumers;

public sealed class CancelOrderConsumer(IMediator mediator) : IConsumer<CancelOrder>
{
    public Task Consume(ConsumeContext<CancelOrder> context)
    {
        return mediator.Send(new CancelOrderCommand(context.Message.OrderId, context.Message.Reason), context.CancellationToken);
    }
}
