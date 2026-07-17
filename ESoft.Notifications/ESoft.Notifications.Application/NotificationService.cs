using ESoft.Notifications.Domain;

namespace ESoft.Notifications.Application;

public interface INotificationSender
{
    Task SendAsync(Notification notification, CancellationToken cancellationToken = default);
}

public sealed class NotificationService(INotificationRepository repository, INotificationSender sender)
{
    public async Task<Notification> SendAsync(SendNotification input, CancellationToken cancellationToken = default)
    {
        var notification = new Notification(Guid.NewGuid(), input.Recipient, input.Subject, input.Body, input.Channel);
        await repository.SaveAsync(notification, cancellationToken);
        try
        {
            await sender.SendAsync(notification, cancellationToken);
            notification.MarkSent();
        }
        catch (Exception exception)
        {
            notification.MarkFailed(exception.Message);
        }
        await repository.SaveAsync(notification, cancellationToken);
        return notification;
    }

    public Task<Notification?> GetAsync(Guid id, CancellationToken cancellationToken = default) => repository.GetAsync(id, cancellationToken);
}

public sealed record SendNotification(string Recipient, string Subject, string Body, NotificationChannel Channel);
