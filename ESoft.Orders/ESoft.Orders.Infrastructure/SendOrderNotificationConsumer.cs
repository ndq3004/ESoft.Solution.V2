using ESoft.Contracts.Notifications.V1.Commands;
using ESoft.Contracts.Notifications.V1.Events;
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
        await publishEndpoint.Publish(new NotificationSent(
            Guid.NewGuid(),
            context.Message.CorrelationId,
            DateTimeOffset.UtcNow,
            context.Message.OrderId), context.CancellationToken);
    }
}
