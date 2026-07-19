namespace ESoft.Contracts.Inventory.V1.Events;

public sealed record InventoryReservationFailed(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    string Reason);
