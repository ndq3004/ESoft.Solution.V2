using System.Security.Cryptography;
using System.Text;
using System.Collections.ObjectModel;

namespace ESoft.Products.Domain;

public sealed class Product
{
    private readonly List<ProductVariant> _variants = [];
    private readonly List<ProductOptionDefinition> _optionDefinitions = [];
    private readonly List<Category> _categories = [];
    private readonly List<CatalogImage> _images = [];
    private readonly List<ProductAttribute> _attributes = [];
    private Brand? _brand;
    private readonly ReadOnlyCollection<ProductVariant> _variantsView;
    private readonly ReadOnlyCollection<ProductOptionDefinition> _optionDefinitionsView;
    private readonly ReadOnlyCollection<Category> _categoriesView;
    private readonly ReadOnlyCollection<CatalogImage> _imagesView;
    private readonly ReadOnlyCollection<ProductAttribute> _attributesView;

    private Product()
    {
        Name = null!;
        Description = null!;
        _variantsView = _variants.AsReadOnly();
        _optionDefinitionsView = _optionDefinitions.AsReadOnly();
        _categoriesView = _categories.AsReadOnly();
        _imagesView = _images.AsReadOnly();
        _attributesView = _attributes.AsReadOnly();
    }

    public Product(
        Guid id,
        string name,
        string description,
        decimal rating,
        bool isActive,
        Brand? brand,
        IEnumerable<Category> categories,
        Guid? primaryCategoryId,
        IEnumerable<ProductOptionDefinition> optionDefinitions,
        IEnumerable<ProductVariant> variants,
        Guid? defaultVariantId,
        IEnumerable<CatalogImage> images,
        IEnumerable<ProductAttribute>? attributes = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Product ID is required.", nameof(id));
        Id = id;
        Name = Require(name, nameof(name));
        Description = Require(description, nameof(description));
        Rating = rating;
        IsActive = isActive;
        _brand = brand;
        BrandId = brand?.Id;

        _categories = categories.OrderBy(category => category.SortOrder).ThenBy(category => category.Id).ToList();
        _categoriesView = _categories.AsReadOnly();
        if (_categories.Select(category => category.Id).Distinct().Count() != _categories.Count)
            throw new ArgumentException("Category memberships must be unique.", nameof(categories));
        if (primaryCategoryId is { } categoryId && _categories.All(category => category.Id != categoryId))
            throw new CatalogConflictException(
                "PRODUCT_PRIMARY_CATEGORY_MEMBERSHIP_INVALID",
                "The primary Category must belong to the Product.");
        PrimaryCategoryId = primaryCategoryId;

        _optionDefinitions = optionDefinitions
            .OrderBy(definition => definition.DisplayOrder)
            .ThenBy(definition => definition.Id)
            .ToList();
        _optionDefinitionsView = _optionDefinitions.AsReadOnly();
        if (_optionDefinitions.Select(definition => definition.Id).Distinct().Count() != _optionDefinitions.Count ||
            _optionDefinitions.Select(definition => definition.Key).Distinct(StringComparer.Ordinal).Count() !=
            _optionDefinitions.Count)
            throw new ArgumentException("Option definition IDs and keys must be unique.", nameof(optionDefinitions));

        foreach (var variant in variants)
            AddVariant(variant);
        _variantsView = _variants.AsReadOnly();

        if (defaultVariantId is { } variantId && _variants.All(variant => variant.Id != variantId))
            throw new CatalogConflictException(
                "PRODUCT_DEFAULT_VARIANT_INVALID",
                "The default Variant must belong to the Product.");
        DefaultVariantId = defaultVariantId;
        _images = CatalogImage.Order(images).ToList();
        _imagesView = _images.AsReadOnly();
        _attributes = ValidateAttributes(attributes ?? []).ToList();
        _attributesView = _attributes.AsReadOnly();

        Lifecycle = ProductLifecycle.Draft;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public Product(
        Guid id,
        string name,
        string description,
        string category,
        string brand,
        decimal rating,
        bool isActive,
        IEnumerable<ProductVariant> variants,
        string? primaryImageUri = null)
        : this(
            id,
            name,
            description,
            rating,
            isActive,
            LegacyBrand(brand),
            LegacyCategories(category),
            LegacyCategoryId(category),
            [],
            variants,
            LegacyDefaultVariantId(variants),
            LegacyImages(primaryImageUri))
    {
    }

    public Guid Id { get; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public string Category => PrimaryCategoryId is { } id
        ? _categories.Single(category => category.Id == id).DisplayName
        : string.Empty;
    public string Brand => _brand?.DisplayName ?? string.Empty;
    public bool BrandIsActive => _brand?.IsActive ?? false;
    public Guid? BrandId { get; private set; }
    public Guid? PrimaryCategoryId { get; private set; }
    public decimal Rating { get; }
    public bool IsActive { get; }
    public string? PrimaryImageUri => _images.FirstOrDefault()?.AssetUri;
    public ProductLifecycle Lifecycle { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public long Version { get; private set; }
    public Guid? DefaultVariantId { get; private set; }
    public IReadOnlyCollection<ProductVariant> Variants => _variantsView;
    public IReadOnlyCollection<ProductOptionDefinition> OptionDefinitions => _optionDefinitionsView;
    public IReadOnlyCollection<Category> Categories => _categoriesView;
    public IReadOnlyCollection<CatalogImage> Images => _imagesView;
    public IReadOnlyCollection<ProductAttribute> Attributes => _attributesView;
    public ProductVariant DefaultVariant => DefaultVariantId is { } id
        ? _variants.Single(variant => variant.Id == id)
        : throw new InvalidOperationException("A default Variant has not been selected.");
    public string Sku => DefaultVariant.Sku.Value;
    public decimal Price => DefaultVariant.EffectivePrice(DateTimeOffset.UtcNow).UnitPrice.Amount;
    public string Currency => DefaultVariant.EffectivePrice(DateTimeOffset.UtcNow).UnitPrice.Currency.Code;
    public bool InStock => IsActive && _variants.Any(variant => variant.IsActive && variant.InStock);

    public void AddVariant(ProductVariant variant)
    {
        EnsureNotArchived();

        if (_variants.Any(existing => existing.Id == variant.Id))
            throw new CatalogConflictException("PRODUCT_VARIANT_ID_DUPLICATE", "Variant ID must be unique.");
        if (_variants.Any(existing => existing.Sku == variant.Sku))
            throw new CatalogConflictException("PRODUCT_VARIANT_SKU_DUPLICATE", "Variant SKU must be unique.");

        var expectedOptionIds = _optionDefinitions.Select(definition => definition.Id).Order().ToArray();
        var actualOptionIds = variant.OptionValues.Select(value => value.OptionDefinitionId).Order().ToArray();
        if (!expectedOptionIds.SequenceEqual(actualOptionIds))
            throw new CatalogValidationException(
                [new("VARIANT_OPTION_VALUES_INVALID", "A Variant must supply one value for every Product option.")]);
        if (_optionDefinitions.Count > 0 && _variants.Any(existing =>
                string.Equals(
                    existing.OptionCombinationFingerprint,
                    variant.OptionCombinationFingerprint,
                    StringComparison.Ordinal)))
            throw new CatalogConflictException(
                "PRODUCT_OPTION_COMBINATION_DUPLICATE",
                "Variant option combinations must be unique within a Product.");

        _variants.Add(variant);
    }

    public void AddVariant(ProductVariant variant, bool isDefault, DateTimeOffset atUtc)
    {
        AddVariant(variant);
        if (isDefault)
            DefaultVariantId = variant.Id;
        RecordMutation(atUtc);
    }

    public CatalogPrice ScheduleBasePrice(Guid variantId, CatalogPrice price, DateTimeOffset atUtc)
    {
        EnsureNotArchived();
        var variant = _variants.SingleOrDefault(item => item.Id == variantId)
            ?? throw new KeyNotFoundException($"Variant '{variantId}' does not belong to Product '{Id}'.");
        variant.SchedulePrice(price);
        RecordMutation(atUtc);
        return price;
    }

    public void ReplaceDetails(
        string name,
        string description,
        Brand brand,
        IEnumerable<Category> categories,
        Guid primaryCategoryId,
        IEnumerable<ProductAttribute> attributes,
        DateTimeOffset atUtc)
    {
        EnsureNotArchived();
        ArgumentNullException.ThrowIfNull(brand);
        var validatedName = Require(name, nameof(name));
        var validatedDescription = Require(description, nameof(description));
        var validatedCategories = categories
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Id)
            .ToArray();
        if (validatedCategories.Select(category => category.Id).Distinct().Count() != validatedCategories.Length)
            throw new CatalogValidationException(
                [new("PRODUCT_CATEGORY_DUPLICATE", "Product Category memberships must be unique.")]);
        if (validatedCategories.All(category => category.Id != primaryCategoryId))
            throw new CatalogValidationException(
                [new("PRODUCT_PRIMARY_CATEGORY_MEMBERSHIP_INVALID", "The primary Category must belong to the Product.")]);
        var validatedAttributes = ValidateAttributes(attributes);

        Name = validatedName;
        Description = validatedDescription;
        _brand = brand;
        BrandId = brand.Id;
        _categories.Clear();
        _categories.AddRange(validatedCategories);
        PrimaryCategoryId = primaryCategoryId;
        _attributes.Clear();
        _attributes.AddRange(validatedAttributes);
        RecordMutation(atUtc);
    }

    public void ReplaceImages(IEnumerable<CatalogImage> images, DateTimeOffset atUtc)
    {
        EnsureNotArchived();
        var replacement = CatalogImage.Order(images);
        _images.Clear();
        _images.AddRange(replacement);
        RecordMutation(atUtc);
    }

    public void ReplaceOptionDefinitions(
        IEnumerable<ProductOptionDefinition> optionDefinitions,
        DateTimeOffset atUtc)
    {
        EnsureNotArchived();
        ArgumentNullException.ThrowIfNull(optionDefinitions);
        if (_variants.Count > 0)
            throw new CatalogConflictException(
                "PRODUCT_OPTION_DEFINITIONS_LOCKED",
                "Product option definitions cannot change after a Variant has been added.");

        var replacement = optionDefinitions
            .OrderBy(definition => definition.DisplayOrder)
            .ThenBy(definition => definition.Id)
            .ToArray();
        if (replacement.Select(definition => definition.Id).Distinct().Count() != replacement.Length ||
            replacement.Select(definition => definition.Key).Distinct(StringComparer.Ordinal).Count() !=
            replacement.Length)
            throw new CatalogValidationException(
                [new("PRODUCT_OPTION_DEFINITION_DUPLICATE", "Product option definition IDs and keys must be unique.")]);

        _optionDefinitions.Clear();
        _optionDefinitions.AddRange(replacement);
        RecordMutation(atUtc);
    }

    public void ReplaceVariantImages(Guid variantId, IEnumerable<CatalogImage> images, DateTimeOffset atUtc)
    {
        EnsureNotArchived();
        var variant = _variants.SingleOrDefault(item => item.Id == variantId)
            ?? throw new KeyNotFoundException($"Variant '{variantId}' does not belong to Product '{Id}'.");
        variant.ReplaceImages(images);
        RecordMutation(atUtc);
    }

    public void SetDefaultVariant(Guid variantId, DateTimeOffset atUtc)
    {
        EnsureNotArchived();

        if (_variants.All(variant => variant.Id != variantId))
            throw new CatalogConflictException(
                "PRODUCT_DEFAULT_VARIANT_INVALID",
                "The default Variant must belong to the Product.");

        DefaultVariantId = variantId;
        RecordMutation(atUtc);
    }

    public IReadOnlyCollection<CatalogImage> GalleryFor(Guid variantId)
    {
        var variant = _variants.SingleOrDefault(item => item.Id == variantId)
            ?? throw new KeyNotFoundException($"Variant '{variantId}' does not belong to Product '{Id}'.");
        return variant.Images.Count > 0 ? variant.Images : Images;
    }

    public void Publish(DateTimeOffset atUtc)
    {
        EnsureTransition(ProductLifecycle.Draft, ProductLifecycle.Unpublished);

        var violations = ValidatePublishability(atUtc);
        if (violations.Count > 0)
            throw new CatalogValidationException(violations);

        Lifecycle = ProductLifecycle.Published;
        PublishedAtUtc = atUtc;
        RecordMutation(atUtc);
    }

    public void Unpublish(DateTimeOffset atUtc)
    {
        EnsureTransition(ProductLifecycle.Published);
        Lifecycle = ProductLifecycle.Unpublished;
        RecordMutation(atUtc);
    }

    public void Archive(DateTimeOffset atUtc)
    {
        EnsureTransition(ProductLifecycle.Draft, ProductLifecycle.Unpublished);
        Lifecycle = ProductLifecycle.Archived;
        RecordMutation(atUtc);
    }

    public ProductQuote Quote(Guid? variantId, DateTimeOffset atUtc)
    {
        if (!IsActive) throw new InvalidOperationException($"Product '{Id}' is not active.");
        var variant = variantId is { } id
            ? _variants.SingleOrDefault(item => item.Id == id)
            : DefaultVariantId is { } defaultId
                ? _variants.Single(item => item.Id == defaultId)
                : throw new InvalidOperationException("Variant ID is required.");
        if (variant is null || !variant.IsActive || !variant.InStock)
            throw new InvalidOperationException("The selected product variant is not sellable.");
        var price = variant.EffectivePrice(atUtc);
        return new ProductQuote(Id, variant.Id, variant.Sku.Value, Name, price.UnitPrice, price.Id, atUtc);
    }

    private static string Require(string value, string parameter) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException($"{parameter} is required.", parameter)
            : value.Trim();

    private static ProductAttribute[] ValidateAttributes(IEnumerable<ProductAttribute> attributes)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        var replacement = attributes.OrderBy(attribute => attribute.NormalizedKey, StringComparer.Ordinal).ToArray();
        if (replacement.Select(attribute => attribute.NormalizedKey)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count() != replacement.Length)
            throw new CatalogValidationException(
                [new("PRODUCT_ATTRIBUTE_KEY_DUPLICATE", "Product attribute keys must be unique ignoring case.")]);
        return replacement;
    }

    private IReadOnlyCollection<PublishabilityViolation> ValidatePublishability(DateTimeOffset atUtc)
    {
        var violations = new List<PublishabilityViolation>();

        if (_brand is not { IsActive: true })
            violations.Add(new("PRODUCT_BRAND_REQUIRED", "An active brand is required before publishing."));
        if (PrimaryCategoryId is not { } primaryId ||
            _categories.All(category => category.Id != primaryId || !category.IsActive))
            violations.Add(new(
                "PRODUCT_PRIMARY_CATEGORY_REQUIRED",
                "An active primary category is required before publishing."));
        if (_images.Count == 0)
            violations.Add(new("PRODUCT_IMAGE_REQUIRED", "A product image is required before publishing."));
        if (!_variants.Any(variant => variant.IsActive))
            violations.Add(new("PRODUCT_ACTIVE_VARIANT_REQUIRED", "An active variant is required before publishing."));
        if (DefaultVariantId is not { } defaultId ||
            _variants.All(variant => variant.Id != defaultId || !variant.IsActive) ||
            (_optionDefinitions.Count == 0 && _variants.Count != 1))
            violations.Add(new(
                "PRODUCT_DEFAULT_VARIANT_COUNT_INVALID",
                "A Product must have one active explicit default Variant; Products without options require exactly one Variant."));

        foreach (var variant in _variants.Where(variant => variant.IsActive))
        {
            try
            {
                variant.EffectivePrice(atUtc);
            }
            catch (InvalidOperationException)
            {
                violations.Add(new(
                    "VARIANT_EFFECTIVE_PRICE_REQUIRED",
                    $"Active Variant '{variant.Id}' requires an effective price."));
            }
        }

        return violations;
    }

    private void EnsureTransition(params ProductLifecycle[] permittedSourceStates)
    {
        if (permittedSourceStates.Contains(Lifecycle))
            return;

        throw new CatalogConflictException(
            "PRODUCT_LIFECYCLE_TRANSITION_INVALID",
            $"Product lifecycle cannot transition from '{Lifecycle}'.");
    }

    private void EnsureNotArchived()
    {
        if (Lifecycle != ProductLifecycle.Archived)
            return;

        throw new CatalogConflictException(
            "PRODUCT_LIFECYCLE_TRANSITION_INVALID",
            "Archived Products are terminal and cannot be changed.");
    }

    private void RecordMutation(DateTimeOffset atUtc)
    {
        UpdatedAtUtc = atUtc;
        Version++;
    }

    private static Brand? LegacyBrand(string brand) => string.IsNullOrWhiteSpace(brand)
        ? null
        : new Brand(StableLegacyId($"brand:{brand}"), brand, isActive: true);

    private static Category[] LegacyCategories(string category) => string.IsNullOrWhiteSpace(category)
        ? []
        : [new Category(StableLegacyId($"category:{category}"), category, null, isActive: true, sortOrder: 0)];

    private static Guid? LegacyCategoryId(string category) => string.IsNullOrWhiteSpace(category)
        ? null
        : StableLegacyId($"category:{category}");

    private static Guid? LegacyDefaultVariantId(IEnumerable<ProductVariant> variants)
    {
        var variantArray = variants.Take(2).ToArray();
        return variantArray.Length == 1 ? variantArray[0].Id : null;
    }

    private static CatalogImage[] LegacyImages(string? primaryImageUri) => string.IsNullOrWhiteSpace(primaryImageUri)
        ? []
        :
        [
            new CatalogImage(
                StableLegacyId($"image:{primaryImageUri}"),
                primaryImageUri,
                "Product image",
                displayOrder: 0)
        ];

    private static Guid StableLegacyId(string value) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim().ToUpperInvariant()))[..16]);
}
