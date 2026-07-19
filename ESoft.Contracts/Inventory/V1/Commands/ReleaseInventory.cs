namespace ESoft.Contracts.Inventory.V1.Commands;

public sealed record ReleaseInventory(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId);
