using System.Collections.Concurrent;
using ESoft.Notifications.Application;
using ESoft.Notifications.Domain;

namespace ESoft.Notifications.Infrastructure;

public sealed class InMemoryNotificationRepository : INotificationRepository
{
    private readonly ConcurrentDictionary<Guid, Notification> _notifications = new();
    public Task<Notification?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _notifications.TryGetValue(id, out var notification);
        return Task.FromResult(notification);
    }
    public Task SaveAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        _notifications[notification.Id] = notification;
        return Task.CompletedTask;
    }
}

public sealed class DevelopmentNotificationSender : INotificationSender
{
    public Task SendAsync(Notification notification, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
