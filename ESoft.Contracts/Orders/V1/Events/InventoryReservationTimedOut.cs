namespace ESoft.Contracts.Orders.V1.Events;

public sealed record InventoryReservationTimedOut(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId);
