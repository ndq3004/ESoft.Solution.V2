namespace ESoft.Contracts.Payments.V1.Events;

public sealed record PaymentRefunded(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    Guid PaymentId);
