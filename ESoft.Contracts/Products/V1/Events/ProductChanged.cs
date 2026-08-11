namespace ESoft.Contracts.Products.V1.Events;

public sealed record ProductChanged(
    Guid MessageId,
    Guid CorrelationId,
    Guid ProductId,
    long AggregateVersion,
    DateTimeOffset OccurredAtUtc,
    ProductCatalogSnapshot Snapshot);

public sealed record ProductCatalogSnapshot(
    Guid ProductId,
    string Name,
    string Description,
    string Lifecycle,
    bool IsActive,
    ProductBrandSnapshot? Brand,
    IReadOnlyCollection<ProductCategorySnapshot> Categories,
    Guid? PrimaryCategoryId,
    IReadOnlyCollection<ProductAttributeSnapshot> Attributes,
    IReadOnlyCollection<ProductOptionDefinitionSnapshot> OptionDefinitions,
    Guid? DefaultVariantId,
    IReadOnlyCollection<ProductVariantSnapshot> Variants,
    IReadOnlyCollection<ProductImageSnapshot> Images,
    DateTimeOffset? PublishedAtUtc = null);

public sealed record ProductBrandSnapshot(Guid BrandId, string DisplayName, bool IsActive);

public sealed record ProductCategorySnapshot(
    Guid CategoryId,
    string DisplayName,
    Guid? ParentCategoryId,
    bool IsActive,
    int SortOrder);

public sealed record ProductAttributeSnapshot(string Key, string Value);

public sealed record ProductOptionDefinitionSnapshot(
    Guid OptionDefinitionId,
    string Key,
    string DisplayName,
    int DisplayOrder);

public sealed record ProductVariantSnapshot(
    Guid VariantId,
    string Sku,
    bool IsActive,
    IReadOnlyCollection<VariantOptionValueSnapshot> Options,
    BasePriceSnapshot? CurrentBasePrice,
    IReadOnlyCollection<ProductImageSnapshot> Images);

public sealed record VariantOptionValueSnapshot(Guid OptionDefinitionId, string Value);

public sealed record BasePriceSnapshot(
    Guid PriceVersion,
    decimal Amount,
    string Currency,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc);

public sealed record ProductImageSnapshot(
    Guid ImageId,
    string AssetUri,
    string AltText,
    int DisplayOrder,
    string? ContentType,
    int? Width,
    int? Height);
