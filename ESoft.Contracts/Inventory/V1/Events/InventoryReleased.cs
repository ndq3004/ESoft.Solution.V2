namespace ESoft.Contracts.Inventory.V1.Events;

public sealed record InventoryReleased(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId);
