namespace ESoft.Contracts.Products.V1.Events;

public sealed record VariantBasePriceChanged(
    Guid MessageId,
    Guid CorrelationId,
    Guid ProductId,
    long AggregateVersion,
    DateTimeOffset OccurredAtUtc,
    Guid VariantId,
    BasePriceSnapshot BasePrice,
    ProductCatalogSnapshot Product);
