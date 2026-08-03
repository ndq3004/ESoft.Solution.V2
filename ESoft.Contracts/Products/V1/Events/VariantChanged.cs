namespace ESoft.Contracts.Products.V1.Events;

public sealed record VariantChanged(
    Guid MessageId,
    Guid CorrelationId,
    Guid ProductId,
    long AggregateVersion,
    DateTimeOffset OccurredAtUtc,
    ProductVariantSnapshot Variant,
    ProductCatalogSnapshot Product);
