namespace ESoft.Contracts.Notifications.V1.Commands;

public sealed record SendOrderNotification(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    string Message);
