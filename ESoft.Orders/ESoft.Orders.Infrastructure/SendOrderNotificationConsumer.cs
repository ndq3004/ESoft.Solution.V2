using ESoft.Contracts;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace ESoft.Orders.Infrastructure.Consumers;

public sealed class SendOrderNotificationConsumer(
    IPublishEndpoint publishEndpoint,
    ILogger<SendOrderNotificationConsumer> logger) : IConsumer<SendOrderNotification>
{
    public async Task Consume(ConsumeContext<SendOrderNotification> context)
    {
        logger.LogInformation("Notification for order {OrderId}: {Message}", context.Message.OrderId, context.Message.Message);
        await publishEndpoint.Publish(new NotificationSent(context.Message.OrderId), context.CancellationToken);
    }
}
