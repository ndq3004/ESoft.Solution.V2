namespace ESoft.Contracts.Inventory.V1.Events;

public sealed record VariantAvailabilityChanged(
    Guid MessageId,
    Guid CorrelationId,
    Guid ProductId,
    Guid VariantId,
    string Sku,
    long AvailabilityVersion,
    bool InStock,
    DateTimeOffset OccurredAtUtc);
