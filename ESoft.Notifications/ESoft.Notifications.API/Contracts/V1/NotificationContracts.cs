using System.ComponentModel.DataAnnotations;

namespace ESoft.Notifications.API.Contracts.V1;

public sealed record SendNotificationRequest(
    [property: Required, StringLength(254)] string Recipient,
    [property: Required, StringLength(200)] string Subject,
    [property: Required, StringLength(10000)] string Body,
    [property: Required, StringLength(30)] string Channel);

public sealed record NotificationResponse(
    Guid Id,
    string Recipient,
    string Subject,
    string Channel,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt,
    string? FailureReason);
