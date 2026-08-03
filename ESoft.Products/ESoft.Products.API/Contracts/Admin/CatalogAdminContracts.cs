using ESoft.Products.Domain;

namespace ESoft.Products.API.Contracts.Admin;

public sealed record CreateProductRequest(string Name, string Description, Guid? BrandId);

public sealed record UpdateProductRequest(
    string Name,
    string Description,
    Guid BrandId,
    IReadOnlyCollection<Guid> CategoryIds,
    Guid PrimaryCategoryId,
    IReadOnlyDictionary<string, string> Attributes);

public sealed record AddVariantRequest(
    string Sku,
    IReadOnlyDictionary<Guid, string> OptionValues,
    bool IsDefault);

public sealed record ScheduleBasePriceRequest(
    Guid PriceVersion,
    decimal Amount,
    string Currency,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc);

public sealed record ChangeProductLifecycleRequest(ProductLifecycle Target, DateTimeOffset OccurredAtUtc);

public sealed record CatalogImageRequest(
    Guid Id,
    string AssetUri,
    string AltText,
    int DisplayOrder,
    string? ContentType,
    int? Width,
    int? Height);

public sealed record ReplaceCatalogImagesRequest(IReadOnlyCollection<CatalogImageRequest> Images);

public sealed record CatalogOptionDefinitionRequest(
    Guid Id,
    string Key,
    string DisplayName,
    int DisplayOrder);

public sealed record ReplaceProductOptionDefinitionsRequest(
    IReadOnlyCollection<CatalogOptionDefinitionRequest> Options);

public sealed record CreateBrandRequest(string DisplayName, bool IsActive);

public sealed record CreateCategoryRequest(string DisplayName, Guid? ParentId, bool IsActive, int SortOrder);

public sealed record CatalogMutationResponse(Guid Id, long Version);
