namespace ESoft.Contracts.Payments.V1.Events;

public sealed record PaymentFailed(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    string Reason);
