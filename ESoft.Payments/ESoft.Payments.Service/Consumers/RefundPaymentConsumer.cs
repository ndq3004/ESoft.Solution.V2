using ESoft.Contracts;
using ESoft.Payments.Service.Application;
using MassTransit;
using MediatR;

namespace ESoft.Payments.Service.Consumers;

public sealed class RefundPaymentConsumer(
    IMediator mediator,
    IPublishEndpoint publishEndpoint) : IConsumer<RefundPayment>
{
    public async Task Consume(ConsumeContext<RefundPayment> context)
    {
        await mediator.Send(new RefundPaymentCommand(context.Message.OrderId, context.Message.PaymentId), context.CancellationToken);
        await publishEndpoint.Publish(new PaymentRefunded(context.Message.OrderId, context.Message.PaymentId), context.CancellationToken);
    }
}
