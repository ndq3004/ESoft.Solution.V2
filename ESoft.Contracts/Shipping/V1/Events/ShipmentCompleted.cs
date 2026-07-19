namespace ESoft.Contracts.Shipping.V1.Events;

public sealed record ShipmentCompleted(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    Guid ShipmentId);
