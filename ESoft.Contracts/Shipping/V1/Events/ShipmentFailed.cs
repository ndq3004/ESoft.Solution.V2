namespace ESoft.Contracts.Shipping.V1.Events;

public sealed record ShipmentFailed(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    string Reason);
