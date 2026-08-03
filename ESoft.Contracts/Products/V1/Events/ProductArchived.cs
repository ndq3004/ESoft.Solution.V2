namespace ESoft.Contracts.Products.V1.Events;

public sealed record ProductArchived(
    Guid MessageId,
    Guid CorrelationId,
    Guid ProductId,
    long AggregateVersion,
    DateTimeOffset OccurredAtUtc,
    ProductCatalogSnapshot Snapshot);
