namespace ESoft.Notifications.API.Contracts.V1;

public sealed record SendNotificationRequest(
    string Recipient,
    string Subject,
    string Body,
    string Channel);

public sealed record NotificationResponse(
    Guid Id,
    string Recipient,
    string Subject,
    string Channel,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt,
    string? FailureReason);
