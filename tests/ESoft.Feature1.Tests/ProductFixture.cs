using ESoft.Commerce.Primitives;
using ESoft.Products.Domain;
using System.Security.Cryptography;
using System.Text;

namespace ESoft.Feature1.Tests;

public static class ProductFixture
{
    public static readonly DateTimeOffset Now = new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly Guid ProductId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid BrandId = Guid.Parse("10000000-0000-0000-0000-000000000004");
    private static readonly Guid CategoryId = Guid.Parse("10000000-0000-0000-0000-000000000005");
    private static readonly Guid ProductImageId = Guid.Parse("10000000-0000-0000-0000-000000000006");

    public static Product Draft() => CatalogProduct();

    public static Product Publishable() => PublishableWithoutOptions();

    public static Product PublishableWithoutOptions()
    {
        var variant = Variant("SKU-001");
        return CatalogProduct(
            brand: Brand("Contoso"),
            categories: [Category("Apparel")],
            primaryCategoryId: CategoryId,
            variants: [variant],
            defaultVariantId: variant.Id,
            images: [Image(ProductImageId, 0)]);
    }

    public static Product DraftWithOptions(params string[] optionNames) => CatalogProduct(
        optionDefinitions: optionNames.Select(OptionDefinition).ToArray());

    public static ProductVariant Variant(string sku, params (string Key, string Value)[] optionValues) =>
        Variant(sku, optionValues, []);

    public static ProductVariant Variant(
        string sku,
        (string Key, string Value)[]? optionValues = null,
        IEnumerable<CatalogImage>? images = null) =>
        new(
            StableId($"variant:{sku.Trim().ToUpperInvariant()}"),
            new Sku(sku),
            isActive: true,
            inStock: true,
            [new CatalogPrice(StableId($"price:{sku.Trim().ToUpperInvariant()}"), Usd(10m), Now.AddDays(-1))],
            (optionValues ?? []).Select(value =>
                new VariantOptionValue(OptionId(value.Key), value.Value)),
            images ?? []);

    public static Product PublishableWithOptions(string defaultSku, params ProductVariant[] variants) =>
        CatalogProduct(
            brand: Brand("Contoso"),
            categories: [Category("Apparel")],
            primaryCategoryId: CategoryId,
            optionDefinitions: [OptionDefinition("Color")],
            variants: variants,
            defaultVariantId: variants.Single(variant => variant.Sku.Value == defaultSku).Id,
            images: [Image(ProductImageId, 0)]);

    public static Product PublishableWithTaxonomyState(bool brandIsActive, bool primaryCategoryIsActive)
    {
        var variant = Variant("SKU-001");
        return CatalogProduct(
            brand: Brand("Contoso", brandIsActive),
            categories: [Category("Apparel", primaryCategoryIsActive)],
            primaryCategoryId: CategoryId,
            variants: [variant],
            defaultVariantId: variant.Id,
            images: [Image(ProductImageId, 0)]);
    }

    public static Product CatalogProduct(
        Brand? brand = null,
        IEnumerable<Category>? categories = null,
        Guid? primaryCategoryId = null,
        IEnumerable<ProductOptionDefinition>? optionDefinitions = null,
        IEnumerable<ProductVariant>? variants = null,
        Guid? defaultVariantId = null,
        IEnumerable<CatalogImage>? images = null) =>
        new(
            ProductId,
            "Product",
            "Product description",
            rating: 0m,
            isActive: true,
            brand,
            categories ?? [],
            primaryCategoryId,
            optionDefinitions ?? [],
            variants ?? [],
            defaultVariantId,
            images ?? []);

    public static Brand Brand(string name, bool isActive = true) => new(BrandId, name, isActive);

    public static Category Category(string name, bool isActive = true) =>
        new(CategoryId, name, parentId: null, isActive, sortOrder: 0);

    public static ProductOptionDefinition OptionDefinition(string key) =>
        new(OptionId(key), key, key, displayOrder: 0);

    public static CatalogImage Image(Guid id, int order) =>
        new(id, $"https://assets.example.test/{id:N}.jpg", "Product image", order, "image/jpeg", 800, 800);

    public static Money Usd(decimal amount) => new(amount, "USD");

    private static Guid OptionId(string key) => StableId($"option:{key.Trim().ToUpperInvariant()}");

    private static Guid StableId(string value) => new(SHA256.HashData(Encoding.UTF8.GetBytes(value))[..16]);
}
