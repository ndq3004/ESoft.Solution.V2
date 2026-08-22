using ESoft.Contracts.Payments.V1.Commands;
using ESoft.Contracts.Payments.V1.Events;
using ESoft.Contracts.Common.V1;
using ESoft.Payments.Service.Application;
using MassTransit;
using MediatR;

namespace ESoft.Payments.Service.Consumers;

public sealed class ChargePaymentConsumer(
    IMediator mediator,
    IPublishEndpoint publishEndpoint,
    ILogger<ChargePaymentConsumer> logger) : IConsumer<ChargePayment>
{
    public async Task Consume(ConsumeContext<ChargePayment> context)
    {
        try
        {
            var result = await mediator.Send(new ChargePaymentCommand(
                context.Message.OrderId,
                context.Message.CustomerId,
                context.Message.Amount,
                context.Message.Currency), context.CancellationToken);

            await publishEndpoint.Publish(new PaymentCharged(
                MessageIdentity.Create(context.Message.OrderId, "payment-charged"),
                context.Message.CorrelationId,
                DateTimeOffset.UtcNow,
                context.Message.OrderId,
                result.PaymentId), context.CancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Payment failed for order {OrderId}.", context.Message.OrderId);
            await publishEndpoint.Publish(new PaymentFailed(
                MessageIdentity.Create(context.Message.OrderId, "payment-failed"),
                context.Message.CorrelationId,
                DateTimeOffset.UtcNow,
                context.Message.OrderId,
                ex.Message), context.CancellationToken);
        }
    }
}
