using ESoft.Products.Domain;

namespace ESoft.Products.Application.Products;

public sealed record PagedResult<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int Total);

public sealed record PublicBrand(Guid Id, string DisplayName);

public sealed record PublicCategory(Guid Id, string DisplayName, Guid? ParentId);

public sealed record PublicProductOption(Guid Id, string Key, string DisplayName, int DisplayOrder);

public sealed record PublicCatalogImage(
    Guid Id,
    string AssetUri,
    string AltText,
    int DisplayOrder,
    string? ContentType,
    int? Width,
    int? Height);

public sealed record PublicProductVariant(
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
    IReadOnlyCollection<PublicCatalogImage> Images);

public sealed record PublicProductSummary(
    Guid Id,
    string Name,
    string Description,
    decimal Rating,
    PublicBrand? Brand,
    IReadOnlyCollection<PublicCategory> Categories,
    Guid? PrimaryCategoryId,
    Guid? DefaultVariantId,
    PublicProductVariant? DefaultVariant,
    IReadOnlyCollection<PublicCatalogImage> Images,
    long SourceVersion,
    DateTimeOffset? PublishedAtUtc);

public sealed record PublicProductDetail(
    Guid Id,
    string Name,
    string Description,
    decimal Rating,
    PublicBrand? Brand,
    IReadOnlyCollection<PublicCategory> Categories,
    Guid? PrimaryCategoryId,
    IReadOnlyDictionary<string, string> Attributes,
    IReadOnlyCollection<PublicProductOption> OptionDefinitions,
    Guid? DefaultVariantId,
    IReadOnlyCollection<PublicProductVariant> Variants,
    IReadOnlyCollection<PublicCatalogImage> Images);

public sealed record PublicVariantAvailability(
    Guid VariantId,
    string Availability,
    DateTimeOffset OccurredAtUtc);

public sealed record PublicVariantSnapshot(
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

public interface IPublicProductQueryRepository
{
    Task<PagedResult<Product>> ListPublishedAsync(
        int page,
        int pageSize,
        Guid? categoryId,
        Guid? brandId,
        CancellationToken cancellationToken);
    Task<Product?> FindPublishedAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Product>> FindPublishedByVariantIdsAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<Guid, PublicVariantAvailability>> GetAvailabilityAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken);
}

public sealed class PublicProductQueryService(
    IPublicProductQueryRepository repository,
    TimeSpan availabilityMaximumAge)
{
    public async Task<PagedResult<PublicProductSummary>> ListAsync(
        int page,
        int pageSize,
        Guid? categoryId,
        Guid? brandId,
        DateTimeOffset atUtc,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var published = await repository.ListPublishedAsync(
            page,
            pageSize,
            categoryId,
            brandId,
            cancellationToken);
        var variantIds = published.Items.SelectMany(product => product.Variants)
            .Where(variant => variant.IsActive)
            .Select(variant => variant.Id)
            .ToArray();
        var availability = await repository.GetAvailabilityAsync(variantIds, cancellationToken);

        return new(
            published.Items.Select(product => ToSummary(product, availability, atUtc)).ToArray(),
            published.Page,
            published.PageSize,
            published.Total);
    }

    public async Task<PublicProductDetail?> GetAsync(
        Guid productId,
        DateTimeOffset atUtc,
        CancellationToken cancellationToken)
    {
        var product = await repository.FindPublishedAsync(productId, cancellationToken);
        if (product is null)
            return null;

        var variantIds = product.Variants.Where(variant => variant.IsActive).Select(variant => variant.Id).ToArray();
        var availability = await repository.GetAvailabilityAsync(variantIds, cancellationToken);
        return ToDetail(product, availability, atUtc);
    }

    public async Task<ProductQuote?> QuoteAsync(
        Guid productId,
        Guid variantId,
        DateTimeOffset atUtc,
        CancellationToken cancellationToken)
    {
        var product = await repository.FindPublishedAsync(productId, cancellationToken);
        if (product is null)
            return null;

        var variant = product.Variants.SingleOrDefault(item => item.Id == variantId && item.IsActive);
        if (variant is null)
            return null;

        try
        {
            var price = variant.EffectivePrice(atUtc);
            return new(
                product.Id,
                variant.Id,
                variant.Sku.Value,
                product.Name,
                price.UnitPrice,
                price.Id,
                atUtc);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public async Task<IReadOnlyCollection<PublicVariantSnapshot>> GetVariantSnapshotsAsync(
        IReadOnlyCollection<Guid> variantIds,
        DateTimeOffset atUtc,
        CancellationToken cancellationToken)
    {
        var requested = variantIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (requested.Length == 0) return [];
        if (requested.Length > 200) throw new ArgumentOutOfRangeException(nameof(variantIds), "At most 200 variants can be requested.");

        var products = await repository.FindPublishedByVariantIdsAsync(requested, cancellationToken);
        var availability = await repository.GetAvailabilityAsync(requested, cancellationToken);
        var results = new List<PublicVariantSnapshot>(requested.Length);
        foreach (var product in products)
        {
            foreach (var variant in product.Variants.Where(x => x.IsActive && requested.Contains(x.Id)))
            {
                var current = ToVariant(product, variant, availability, atUtc);
                results.Add(new PublicVariantSnapshot(
                    product.Id,
                    current.Id,
                    product.Name,
                    current.Sku,
                    current.UnitPrice,
                    current.Currency,
                    current.PriceVersion,
                    current.Availability,
                    current.AvailabilityAsOfUtc,
                    current.IsSellable,
                    atUtc));
            }
        }
        return results;
    }

    private PublicProductSummary ToSummary(
        Product product,
        IReadOnlyDictionary<Guid, PublicVariantAvailability> availability,
        DateTimeOffset atUtc)
    {
        var defaultVariant = product.DefaultVariantId is { } defaultId
            ? product.Variants.SingleOrDefault(variant => variant.Id == defaultId && variant.IsActive)
            : null;
        return new(
            product.Id,
            product.Name,
            product.Description,
            product.Rating,
            ToBrand(product),
            product.Categories.Select(ToCategory).ToArray(),
            product.PrimaryCategoryId,
            product.DefaultVariantId,
            defaultVariant is null ? null : ToVariant(product, defaultVariant, availability, atUtc),
            product.Images.Select(ToImage).ToArray(),
            product.Version,
            product.PublishedAtUtc);
    }

    private PublicProductDetail ToDetail(
        Product product,
        IReadOnlyDictionary<Guid, PublicVariantAvailability> availability,
        DateTimeOffset atUtc) =>
        new(
            product.Id,
            product.Name,
            product.Description,
            product.Rating,
            ToBrand(product),
            product.Categories.Select(ToCategory).ToArray(),
            product.PrimaryCategoryId,
            product.Attributes.ToDictionary(attribute => attribute.Key, attribute => attribute.Value),
            product.OptionDefinitions.Select(option =>
                new PublicProductOption(option.Id, option.Key, option.DisplayName, option.DisplayOrder)).ToArray(),
            product.DefaultVariantId,
            product.Variants.Where(variant => variant.IsActive)
                .Select(variant => ToVariant(product, variant, availability, atUtc))
                .ToArray(),
            product.Images.Select(ToImage).ToArray());

    private PublicProductVariant ToVariant(
        Product product,
        ProductVariant variant,
        IReadOnlyDictionary<Guid, PublicVariantAvailability> availabilityByVariant,
        DateTimeOffset atUtc)
    {
        CatalogPrice? price;
        try
        {
            price = variant.EffectivePrice(atUtc);
        }
        catch (InvalidOperationException)
        {
            price = null;
        }
        availabilityByVariant.TryGetValue(variant.Id, out var projection);
        var availability = CurrentAvailability(projection, atUtc);
        var options = variant.OptionValues.ToDictionary(
            value => product.OptionDefinitions.Single(option => option.Id == value.OptionDefinitionId).Key,
            value => value.Value);

        return new(
            variant.Id,
            variant.Sku.Value,
            variant.IsActive,
            options,
            price?.UnitPrice.Amount,
            price?.UnitPrice.Currency.Code,
            price?.Id,
            availability,
            projection?.OccurredAtUtc,
            price is not null && availability == "InStock",
            product.GalleryFor(variant.Id).Select(ToImage).ToArray());
    }

    private string CurrentAvailability(PublicVariantAvailability? projection, DateTimeOffset atUtc)
    {
        if (projection is null || projection.OccurredAtUtc > atUtc ||
            atUtc - projection.OccurredAtUtc > availabilityMaximumAge)
            return "Unknown";

        if (string.Equals(projection.Availability, "InStock", StringComparison.OrdinalIgnoreCase))
            return "InStock";
        if (string.Equals(projection.Availability, "OutOfStock", StringComparison.OrdinalIgnoreCase))
            return "OutOfStock";
        return "Unknown";
    }

    private static PublicBrand? ToBrand(Product product) => product.BrandId is { } brandId
        ? new PublicBrand(brandId, product.Brand)
        : null;

    private static PublicCategory ToCategory(Category category) =>
        new(category.Id, category.DisplayName, category.ParentId);

    private static PublicCatalogImage ToImage(CatalogImage image) =>
        new(
            image.Id,
            image.AssetUri,
            image.AltText,
            image.DisplayOrder,
            image.ContentType,
            image.Width,
            image.Height);
}
