namespace ESoft.Contracts.Payments.V1.Commands;

public sealed record ChargePayment(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    Guid CustomerId,
    decimal Amount,
    string Currency = "USD");
