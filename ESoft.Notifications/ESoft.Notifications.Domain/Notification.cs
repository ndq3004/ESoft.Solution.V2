namespace ESoft.Notifications.Domain;

public enum NotificationChannel { Email, Sms, Push }
public enum NotificationStatus { Pending, Sent, Failed }

public sealed class Notification
{
    public Notification(Guid id, string recipient, string subject, string body, NotificationChannel channel)
    {
        if (id == Guid.Empty) throw new ArgumentException("Notification ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(recipient)) throw new ArgumentException("Recipient is required.", nameof(recipient));
        if (string.IsNullOrWhiteSpace(body)) throw new ArgumentException("Body is required.", nameof(body));
        Id = id;
        Recipient = recipient.Trim();
        Subject = subject.Trim();
        Body = body.Trim();
        Channel = channel;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; }
    public string Recipient { get; }
    public string Subject { get; }
    public string Body { get; }
    public NotificationChannel Channel { get; }
    public NotificationStatus Status { get; private set; } = NotificationStatus.Pending;
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? SentAt { get; private set; }
    public string? FailureReason { get; private set; }

    public void MarkSent() { Status = NotificationStatus.Sent; SentAt = DateTimeOffset.UtcNow; FailureReason = null; }
    public void MarkFailed(string reason) { Status = NotificationStatus.Failed; FailureReason = reason; }
}

public interface INotificationRepository
{
    Task<Notification?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Notification notification, CancellationToken cancellationToken = default);
}
