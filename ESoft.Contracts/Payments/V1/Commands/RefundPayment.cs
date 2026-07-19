namespace ESoft.Contracts.Payments.V1.Commands;

public sealed record RefundPayment(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    Guid PaymentId,
    decimal Amount);
