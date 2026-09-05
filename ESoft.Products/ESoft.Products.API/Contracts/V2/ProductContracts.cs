namespace ESoft.Products.API.Contracts.V2;

public sealed record BrandResponse(Guid Id, string DisplayName);

public sealed record CategoryResponse(Guid Id, string DisplayName, Guid? ParentId);

public sealed record ProductOptionDefinitionResponse(Guid Id, string Key, string DisplayName, int DisplayOrder);

public sealed record CatalogImageResponse(
    Guid Id,
    string AssetUri,
    string AltText,
    int DisplayOrder,
    string? ContentType,
    int? Width,
    int? Height);

public sealed record ProductVariantResponse(
    Guid Id,
    string Sku,
    bool IsActive,
    IReadOnlyDictionary<string, string> Options,
    decimal? UnitPrice,
    string? Currency,
    Guid? PriceVersion,
    string Availability,
    DateTimeOffset? AvailabilityAsOfUtc,
    bool IsSellable,
    IReadOnlyCollection<CatalogImageResponse> Images);

public sealed record ProductSummaryResponse(
    Guid Id,
    string Name,
    string Description,
    decimal Rating,
    BrandResponse? Brand,
    IReadOnlyCollection<CategoryResponse> Categories,
    Guid? PrimaryCategoryId,
    Guid? DefaultVariantId,
    ProductVariantResponse? DefaultVariant,
    IReadOnlyCollection<CatalogImageResponse> Images);

public sealed record ProductCollectionResponse(
    IReadOnlyCollection<ProductSummaryResponse> Items,
    int Page,
    int PageSize,
    int Total);

public sealed record ProductDetailResponse(
    Guid Id,
    string Name,
    string Description,
    decimal Rating,
    BrandResponse? Brand,
    IReadOnlyCollection<CategoryResponse> Categories,
    Guid? PrimaryCategoryId,
    IReadOnlyDictionary<string, string> Attributes,
    IReadOnlyCollection<ProductOptionDefinitionResponse> OptionDefinitions,
    Guid? DefaultVariantId,
    IReadOnlyCollection<ProductVariantResponse> Variants,
    IReadOnlyCollection<CatalogImageResponse> Images);

public sealed record ProductVariantQuoteResponse(
    Guid ProductId,
    Guid VariantId,
    string Sku,
    string DisplayName,
    decimal UnitPrice,
    string Currency,
    Guid PriceVersion,
    DateTimeOffset CalculatedAtUtc);

public sealed record VariantSnapshotBatchRequest(IReadOnlyCollection<Guid> VariantIds);

public sealed record ProductVariantSnapshotResponse(
    Guid ProductId,
    Guid VariantId,
    string ProductName,
    string Sku,
    decimal? UnitPrice,
    string? Currency,
    Guid? PriceVersion,
    string Availability,
    DateTimeOffset? AvailabilityAsOfUtc,
    bool IsSellable,
    DateTimeOffset CalculatedAtUtc);

public sealed record VariantSnapshotBatchResponse(IReadOnlyCollection<ProductVariantSnapshotResponse> Items);
