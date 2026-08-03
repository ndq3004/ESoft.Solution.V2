using ESoft.Products.Domain;

namespace ESoft.Products.Application.Products;

public sealed record CreateProductCommand(
    string Name,
    string Description,
    Guid? BrandId,
    string IdempotencyKey);

public sealed record UpdateProductCommand(
    Guid ProductId,
    long ExpectedVersion,
    string Name,
    string Description,
    Guid BrandId,
    IReadOnlyCollection<Guid> CategoryIds,
    Guid PrimaryCategoryId,
    IReadOnlyDictionary<string, string> Attributes);

public sealed record AddVariantCommand(
    Guid ProductId,
    long ExpectedVersion,
    string Sku,
    IReadOnlyDictionary<Guid, string> OptionValues,
    bool IsDefault);

public sealed record ScheduleBasePriceCommand(
    Guid ProductId,
    Guid VariantId,
    long ExpectedVersion,
    Guid PriceVersion,
    decimal Amount,
    string Currency,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc);

public sealed record CatalogImageInput(
    Guid Id,
    string AssetUri,
    string AltText,
    int DisplayOrder,
    string? ContentType,
    int? Width,
    int? Height);

public sealed record ReplaceProductImagesCommand(
    Guid ProductId,
    long ExpectedVersion,
    IReadOnlyCollection<CatalogImageInput> Images);

public sealed record ProductOptionDefinitionInput(
    Guid Id,
    string Key,
    string DisplayName,
    int DisplayOrder);

public sealed record ReplaceProductOptionDefinitionsCommand(
    Guid ProductId,
    long ExpectedVersion,
    IReadOnlyCollection<ProductOptionDefinitionInput> Options);

public sealed record ReplaceVariantImagesCommand(
    Guid ProductId,
    Guid VariantId,
    long ExpectedVersion,
    IReadOnlyCollection<CatalogImageInput> Images);

public sealed record ChangeProductLifecycleCommand(
    Guid ProductId,
    long ExpectedVersion,
    ProductLifecycle Target,
    DateTimeOffset OccurredAtUtc);

public sealed record CatalogCommandResult(Guid Id, long Version);

public sealed class CatalogConcurrencyException(long currentVersion)
    : InvalidOperationException("The supplied catalog version is stale.")
{
    public long CurrentVersion { get; } = currentVersion;
}
