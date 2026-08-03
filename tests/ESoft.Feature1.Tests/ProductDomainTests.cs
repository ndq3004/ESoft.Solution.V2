using ESoft.Products.Domain;
using Xunit;

namespace ESoft.Feature1.Tests;

public sealed class ProductDomainTests
{
    [Fact]
    public void NewProductStartsAsDraft() =>
        Assert.Equal(ProductLifecycle.Draft, ProductFixture.Draft().Lifecycle);

    [Fact]
    public void PublishedProductCanBeUnpublishedAndRepublished()
    {
        var product = ProductFixture.Publishable();
        product.Publish(ProductFixture.Now);
        product.Unpublish(ProductFixture.Now.AddMinutes(1));
        product.Publish(ProductFixture.Now.AddMinutes(2));
        Assert.Equal(ProductLifecycle.Published, product.Lifecycle);
    }

    [Fact]
    public void ArchivedProductIsTerminal()
    {
        var product = ProductFixture.Draft();
        product.Archive(ProductFixture.Now);
        Assert.Throws<CatalogConflictException>(() => product.Publish(ProductFixture.Now));
    }

    [Fact]
    public void ArchivedProductRejectsVariantAddition()
    {
        var product = ProductFixture.Draft();
        product.Archive(ProductFixture.Now);

        var error = Assert.Throws<CatalogConflictException>(() =>
            product.AddVariant(ProductFixture.Variant("LATE")));

        Assert.Equal("PRODUCT_LIFECYCLE_TRANSITION_INVALID", error.Code);
        Assert.Empty(product.Variants);
    }

    [Fact]
    public void ArchivedProductRejectsDefaultVariantSelection()
    {
        var product = ProductFixture.PublishableWithoutOptions();
        var originalDefaultVariantId = product.DefaultVariantId;
        product.Archive(ProductFixture.Now);

        var error = Assert.Throws<CatalogConflictException>(() =>
            product.SetDefaultVariant(product.Variants.Single().Id, ProductFixture.Now.AddMinutes(1)));

        Assert.Equal("PRODUCT_LIFECYCLE_TRANSITION_INVALID", error.Code);
        Assert.Equal(originalDefaultVariantId, product.DefaultVariantId);
    }

    [Fact]
    public void PublishReturnsAllViolationsForIncompleteDraft()
    {
        var exception = Assert.Throws<CatalogValidationException>(
            () => ProductFixture.Draft().Publish(ProductFixture.Now));
        Assert.Contains(exception.Violations, x => x.Code == "PRODUCT_BRAND_REQUIRED");
        Assert.Contains(exception.Violations, x => x.Code == "PRODUCT_PRIMARY_CATEGORY_REQUIRED");
        Assert.Contains(exception.Violations, x => x.Code == "PRODUCT_IMAGE_REQUIRED");
        Assert.Contains(exception.Violations, x => x.Code == "PRODUCT_ACTIVE_VARIANT_REQUIRED");
    }

    [Fact]
    public void SkuIsNormalizedAndImmutable()
    {
        var variant = ProductFixture.Variant(" sku-001 ");

        Assert.Equal("SKU-001", variant.Sku.Value);
        Assert.DoesNotContain(typeof(ProductVariant).GetMethods(), method => method.Name == "ChangeSku");
    }

    [Fact]
    public void ProductVariantRejectsUninitializedSku()
    {
        var error = Assert.Throws<ArgumentException>(() => new ProductVariant(
            Guid.Parse("70000000-0000-0000-0000-000000000001"),
            default,
            isActive: true,
            inStock: true,
            [
                new CatalogPrice(
                    Guid.Parse("70000000-0000-0000-0000-000000000002"),
                    ProductFixture.Usd(10m),
                    ProductFixture.Now)
            ]));

        Assert.Equal("sku", error.ParamName);
    }

    [Fact]
    public void ProductCollectionViewsRejectMutation()
    {
        var category = ProductFixture.Category("Apparel");
        var option = ProductFixture.OptionDefinition("Color");
        var image = ProductFixture.Image(Guid.Parse("71000000-0000-0000-0000-000000000001"), 0);
        var variant = ProductFixture.Variant("RED", ("Color", "Red"));
        var product = ProductFixture.CatalogProduct(
            categories: [category],
            primaryCategoryId: category.Id,
            optionDefinitions: [option],
            variants: [variant],
            defaultVariantId: variant.Id,
            images: [image]);

        Assert.Throws<NotSupportedException>(() =>
            ((ICollection<ProductVariant>)product.Variants).Add(
                ProductFixture.Variant("BLUE", ("Color", "Blue"))));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<ProductOptionDefinition>)product.OptionDefinitions)[0] =
                ProductFixture.OptionDefinition("Size"));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<Category>)product.Categories)[0] = ProductFixture.Category("Replacement"));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CatalogImage>)product.Images)[0] =
                ProductFixture.Image(Guid.Parse("71000000-0000-0000-0000-000000000002"), 0));
    }

    [Fact]
    public void VariantCollectionViewsRejectMutation()
    {
        var image = ProductFixture.Image(Guid.Parse("72000000-0000-0000-0000-000000000001"), 0);
        var variant = ProductFixture.Variant(
            "RED",
            [("Color", "Red")],
            [image]);

        Assert.Throws<NotSupportedException>(() =>
            ((IList<VariantOptionValue>)variant.OptionValues)[0] =
                new VariantOptionValue(ProductFixture.OptionDefinition("Size").Id, "M"));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CatalogPrice>)variant.Prices)[0] =
                new CatalogPrice(
                    Guid.Parse("72000000-0000-0000-0000-000000000002"),
                    ProductFixture.Usd(20m),
                    ProductFixture.Now));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CatalogImage>)variant.Images)[0] =
                ProductFixture.Image(Guid.Parse("72000000-0000-0000-0000-000000000003"), 0));
    }

    [Fact]
    public void ProductRejectsDuplicateOptionCombination()
    {
        var longValue = new string('x', 2_048);
        var product = ProductFixture.DraftWithOptions("Color", "Size");
        var first = ProductFixture.Variant("RED-S-1", ("Color", longValue), ("Size", "S"));
        product.AddVariant(first);

        Assert.Equal(64, first.OptionCombinationFingerprint.Length);

        var error = Assert.Throws<CatalogConflictException>(() =>
            product.AddVariant(ProductFixture.Variant(
                "RED-S-2",
                ("Color", $" {longValue.ToUpperInvariant()} "),
                ("Size", "s"))));

        Assert.Equal("PRODUCT_OPTION_COMBINATION_DUPLICATE", error.Code);
    }

    [Fact]
    public void ProductRejectsIncompleteOptionCombination()
    {
        var product = ProductFixture.DraftWithOptions("Color", "Size");

        var error = Assert.Throws<CatalogValidationException>(() =>
            product.AddVariant(ProductFixture.Variant("RED", ("Color", "Red"))));

        Assert.Contains(error.Violations, violation => violation.Code == "VARIANT_OPTION_VALUES_INVALID");
    }

    [Fact]
    public void ProductWithoutOptionsRequiresExactlyOneVariantWhenPublished()
    {
        var product = ProductFixture.PublishableWithoutOptions();
        product.AddVariant(ProductFixture.Variant("SECOND"));

        var error = Assert.Throws<CatalogValidationException>(() => product.Publish(ProductFixture.Now));

        Assert.Contains(error.Violations, violation =>
            violation.Code == "PRODUCT_DEFAULT_VARIANT_COUNT_INVALID");
    }

    [Fact]
    public void DefaultVariantUsesExplicitSelection()
    {
        var product = ProductFixture.PublishableWithOptions(
            defaultSku: "BLUE",
            ProductFixture.Variant("RED", ("Color", "Red")),
            ProductFixture.Variant("BLUE", ("Color", "Blue")));

        Assert.Equal("BLUE", product.DefaultVariant.Sku.Value);
    }

    [Fact]
    public void VariantRejectsOverlappingPricePeriods()
    {
        var error = Assert.Throws<CatalogConflictException>(() => new ProductVariant(
            Guid.Parse("20000000-0000-0000-0000-000000000001"),
            new Sku("SKU"),
            isActive: true,
            inStock: true,
            [
                new CatalogPrice(
                    Guid.Parse("20000000-0000-0000-0000-000000000002"),
                    ProductFixture.Usd(10m),
                    ProductFixture.Now,
                    ProductFixture.Now.AddDays(2)),
                new CatalogPrice(
                    Guid.Parse("20000000-0000-0000-0000-000000000003"),
                    ProductFixture.Usd(11m),
                    ProductFixture.Now.AddDays(1))
            ]));

        Assert.Equal("VARIANT_PRICE_PERIOD_OVERLAP", error.Code);
    }

    [Fact]
    public void EffectivePriceReturnsStablePriceVersion()
    {
        var expectedVersion = Guid.Parse("30000000-0000-0000-0000-000000000002");
        var variant = new ProductVariant(
            Guid.Parse("30000000-0000-0000-0000-000000000001"),
            new Sku("SKU"),
            isActive: true,
            inStock: true,
            [
                new CatalogPrice(
                    Guid.Parse("30000000-0000-0000-0000-000000000003"),
                    ProductFixture.Usd(10m),
                    ProductFixture.Now.AddDays(-2),
                    ProductFixture.Now),
                new CatalogPrice(
                    expectedVersion,
                    ProductFixture.Usd(12m),
                    ProductFixture.Now)
            ]);

        var price = variant.EffectivePrice(ProductFixture.Now.AddMinutes(1));

        Assert.Equal(expectedVersion, price.Id);
        Assert.Equal(12m, price.UnitPrice.Amount);
    }

    [Fact]
    public void CategoryRejectsAncestorCycle()
    {
        var category = ProductFixture.Category("Apparel");

        var error = Assert.Throws<CatalogConflictException>(() => category.SetParent(
            Guid.Parse("40000000-0000-0000-0000-000000000002"),
            [Guid.Parse("40000000-0000-0000-0000-000000000003"), category.Id]));

        Assert.Equal("CATEGORY_ANCESTOR_CYCLE", error.Code);
    }

    [Fact]
    public void PublishedProductRequiresActivePrimaryCategoryAndBrand()
    {
        var product = ProductFixture.PublishableWithTaxonomyState(
            brandIsActive: false,
            primaryCategoryIsActive: false);

        var error = Assert.Throws<CatalogValidationException>(() => product.Publish(ProductFixture.Now));

        Assert.Contains(error.Violations, violation => violation.Code == "PRODUCT_BRAND_REQUIRED");
        Assert.Contains(error.Violations, violation => violation.Code == "PRODUCT_PRIMARY_CATEGORY_REQUIRED");
    }

    [Fact]
    public void VariantGalleryFallsBackToProductGallery()
    {
        var productImage = ProductFixture.Image(
            Guid.Parse("50000000-0000-0000-0000-000000000001"),
            order: 0);
        var variant = ProductFixture.Variant("SKU");
        var product = ProductFixture.CatalogProduct(
            variants: [variant],
            defaultVariantId: variant.Id,
            images: [productImage]);

        Assert.Equal([productImage.Id], product.GalleryFor(variant.Id).Select(image => image.Id));
    }

    [Fact]
    public void ImageOrderIsDeterministic()
    {
        var firstId = Guid.Parse("60000000-0000-0000-0000-000000000001");
        var secondId = Guid.Parse("60000000-0000-0000-0000-000000000002");
        var thirdId = Guid.Parse("60000000-0000-0000-0000-000000000003");
        var variant = ProductFixture.Variant(
            "SKU",
            images:
            [
                ProductFixture.Image(thirdId, order: 2),
                ProductFixture.Image(secondId, order: 1),
                ProductFixture.Image(firstId, order: 1)
            ]);
        var product = ProductFixture.CatalogProduct(
            variants: [variant],
            defaultVariantId: variant.Id,
            images: []);

        Assert.Equal([firstId, secondId, thirdId], product.GalleryFor(variant.Id).Select(image => image.Id));
    }

    [Fact]
    public void ProductRejectsDuplicateImageIds()
    {
        var duplicateId = Guid.Parse("73000000-0000-0000-0000-000000000001");

        var error = Assert.Throws<CatalogConflictException>(() => ProductFixture.CatalogProduct(
            images:
            [
                ProductFixture.Image(duplicateId, 0),
                ProductFixture.Image(duplicateId, 1)
            ]));

        Assert.Equal("CATALOG_IMAGE_ID_DUPLICATE", error.Code);
    }

    [Fact]
    public void ProductAttributesNormalizeKeysAndRejectDuplicates()
    {
        var product = ProductFixture.Draft();

        var error = Assert.Throws<CatalogValidationException>(() => product.ReplaceDetails(
            "Updated product",
            "Updated description",
            ProductFixture.Brand("Updated brand"),
            [ProductFixture.Category("Updated category")],
            ProductFixture.Category("Updated category").Id,
            [new ProductAttribute(" material ", " Cotton "), new ProductAttribute("MATERIAL", "Linen")],
            ProductFixture.Now));

        Assert.Equal("PRODUCT_ATTRIBUTE_KEY_DUPLICATE", Assert.Single(error.Violations).Code);
    }

    [Fact]
    public void ProductRejectsEmptyAttributeKey()
    {
        var error = Assert.Throws<CatalogValidationException>(() => new ProductAttribute(" ", "value"));

        Assert.Equal("PRODUCT_ATTRIBUTE_KEY_REQUIRED", Assert.Single(error.Violations).Code);
    }

    [Fact]
    public void SchedulingPriceClosesCurrentOpenPeriodAndAllowsCurrencyChange()
    {
        var original = new CatalogPrice(
            Guid.Parse("91000000-0000-0000-0000-000000000001"),
            ProductFixture.Usd(10m),
            ProductFixture.Now.AddDays(-1));
        var variant = new ProductVariant(
            Guid.Parse("91000000-0000-0000-0000-000000000002"),
            new Sku("PRICE-CLOSE"),
            true,
            true,
            [original]);
        var product = ProductFixture.CatalogProduct(variants: [variant], defaultVariantId: variant.Id);
        var replacement = new CatalogPrice(
            Guid.Parse("91000000-0000-0000-0000-000000000003"),
            new ESoft.Commerce.Primitives.Money(12m, "EUR"),
            ProductFixture.Now);

        product.ScheduleBasePrice(variant.Id, replacement, ProductFixture.Now);

        Assert.Equal(ProductFixture.Now, variant.Prices.Single(price => price.Id == original.Id).EffectiveToUtc);
        Assert.Equal("EUR", variant.EffectivePrice(ProductFixture.Now).UnitPrice.Currency.Code);
        Assert.Equal(1, product.Version);
    }

    [Fact]
    public void SchedulingPriceRejectsOverlapWithAlreadyScheduledFuturePeriod()
    {
        var variant = new ProductVariant(
            Guid.Parse("92000000-0000-0000-0000-000000000001"),
            new Sku("PRICE-FUTURE"),
            true,
            true,
            [
                new CatalogPrice(
                    Guid.Parse("92000000-0000-0000-0000-000000000002"),
                    ProductFixture.Usd(10m),
                    ProductFixture.Now,
                    ProductFixture.Now.AddDays(5)),
                new CatalogPrice(
                    Guid.Parse("92000000-0000-0000-0000-000000000003"),
                    ProductFixture.Usd(15m),
                    ProductFixture.Now.AddDays(5))
            ]);
        var product = ProductFixture.CatalogProduct(variants: [variant], defaultVariantId: variant.Id);

        var error = Assert.Throws<CatalogConflictException>(() => product.ScheduleBasePrice(
            variant.Id,
            new CatalogPrice(
                Guid.Parse("92000000-0000-0000-0000-000000000004"),
                ProductFixture.Usd(12m),
                ProductFixture.Now.AddDays(3)),
            ProductFixture.Now));

        Assert.Equal("VARIANT_PRICE_PERIOD_OVERLAP", error.Code);
        Assert.Equal(0, product.Version);
    }

    [Fact]
    public void WholeGalleryReplacementIncrementsProductVersionOnce()
    {
        var variant = ProductFixture.Variant("GALLERY-001");
        var product = ProductFixture.CatalogProduct(variants: [variant], defaultVariantId: variant.Id);

        product.ReplaceImages(
            [
                ProductFixture.Image(Guid.Parse("93000000-0000-0000-0000-000000000002"), 1),
                ProductFixture.Image(Guid.Parse("93000000-0000-0000-0000-000000000001"), 0)
            ],
            ProductFixture.Now);
        product.ReplaceVariantImages(
            variant.Id,
            [ProductFixture.Image(Guid.Parse("93000000-0000-0000-0000-000000000003"), 0)],
            ProductFixture.Now.AddMinutes(1));

        Assert.Equal(2, product.Version);
        Assert.Equal([0, 1], product.Images.Select(image => image.DisplayOrder));
        Assert.Equal(
            [Guid.Parse("93000000-0000-0000-0000-000000000003")],
            product.GalleryFor(variant.Id).Select(image => image.Id));
    }
}
