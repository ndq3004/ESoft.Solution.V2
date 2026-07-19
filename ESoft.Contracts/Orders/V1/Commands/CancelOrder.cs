namespace ESoft.Contracts.Orders.V1.Commands;

public sealed record CancelOrder(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    string Reason);
