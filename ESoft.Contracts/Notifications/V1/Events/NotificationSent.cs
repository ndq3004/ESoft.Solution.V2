namespace ESoft.Contracts.Notifications.V1.Events;

public sealed record NotificationSent(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId);
