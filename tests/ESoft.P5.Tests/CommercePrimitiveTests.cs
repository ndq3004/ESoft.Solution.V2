using ESoft.Commerce.Primitives;
using ESoft.Products.Domain;
using ESoft.Orders.Application;
using ESoft.Orders.Domain;
using ESoft.Inventory.Worker.Domain;
using ESoft.Promotions.Domain;

namespace ESoft.P5.Tests;

public sealed class CommercePrimitiveTests
{
    [Theory]
    [InlineData("USD", 1.005, 1.01)]
    [InlineData("VND", 1.5, 2)]
    [InlineData("KWD", 1.2345, 1.235)]
    public void MoneyUsesCurrencyScaleAndCommercialRounding(string code, decimal input, decimal expected)
    {
        var money = new Money(input, new Currency(code));
        Assert.Equal(expected, money.Amount);
    }

    [Fact]
    public void MoneyRejectsCrossCurrencyCalculation()
    {
        var usd = new Money(10, new Currency("USD"));
        var vnd = new Money(10, new Currency("VND"));
        Assert.Throws<InvalidOperationException>(() => usd + vnd);
    }

    [Fact]
    public void SkuIsCanonical()
    {
        Assert.Equal("SKU-001", new Sku(" sku-001 ").Value);
    }

    [Fact]
    public void VariantRejectsOverlappingPricePeriods()
    {
        var now = DateTimeOffset.UtcNow;
        var error = Assert.Throws<CatalogConflictException>(() => new ProductVariant(
            Guid.NewGuid(),
            new Sku("SKU"),
            true,
            true,
            [
                new CatalogPrice(Guid.NewGuid(), new Money(10, "USD"), now, now.AddDays(2)),
                new CatalogPrice(Guid.NewGuid(), new Money(11, "USD"), now.AddDays(1))
            ]));
        Assert.Equal("VARIANT_PRICE_PERIOD_OVERLAP", error.Code);
    }

    [Fact]
    public void QuoteSelectsPriceAtExplicitTimestamp()
    {
        var now = DateTimeOffset.UtcNow;
        var variantId = Guid.NewGuid();
        var expectedVersion = Guid.NewGuid();
        var product = new Product(
            Guid.NewGuid(),
            "Product",
            "Description",
            "Category",
            "Brand",
            0,
            true,
            [
                new ProductVariant(variantId, new Sku("SKU"), true, true,
                [
                    new CatalogPrice(Guid.NewGuid(), new Money(10, "USD"), now.AddDays(-2), now),
                    new CatalogPrice(expectedVersion, new Money(12, "USD"), now)
                ])
            ]);

        var quote = product.Quote(variantId, now.AddMinutes(1));

        Assert.Equal(12m, quote.UnitPrice.Amount);
        Assert.Equal(expectedVersion, quote.PriceVersion);
    }

    [Fact]
    public void OrderSubmissionLineCannotCarryClientPriceOrTotals()
    {
        var properties = typeof(RequestedOrderLine).GetProperties().Select(x => x.Name).ToArray();
        Assert.Equal(
            [nameof(RequestedOrderLine.ProductId), nameof(RequestedOrderLine.VariantId), nameof(RequestedOrderLine.Quantity)],
            properties);
    }

    [Fact]
    public void OrderLineSnapshotsTrustedPriceVersion()
    {
        var priceVersion = Guid.NewGuid();
        var calculatedAt = DateTimeOffset.UtcNow;
        var line = new OrderLine(
            Guid.NewGuid(),
            2,
            10.005m,
            Guid.NewGuid(),
            "SKU",
            "Product",
            "USD",
            priceVersion: priceVersion,
            priceCalculatedAtUtc: calculatedAt);

        Assert.Equal(priceVersion, line.PriceVersion);
        Assert.Equal(calculatedAt, line.PriceCalculatedAtUtc);
    }

    [Fact]
    public void InventoryReservationRequiresCanonicalVariantAndSku()
    {
        Assert.Throws<ArgumentException>(() =>
            new InventoryReservationLine(Guid.NewGuid(), 1, 10m, null, "SKU"));
        Assert.Throws<ArgumentException>(() =>
            new InventoryReservationLine(Guid.NewGuid(), 1, 10m, Guid.NewGuid(), null));
    }

    [Fact]
    public void PromotionUsesSameMoneyRoundingAndExplicitCurrency()
    {
        var now = DateTimeOffset.UtcNow;
        var promotion = new Promotion(
            Guid.NewGuid(), "SAVE", DiscountType.Percentage, 10, 0, "USD",
            now.AddDays(-1), now.AddDays(1));

        var discount = promotion.CalculateDiscount(new Money(10.05m, "USD"), now);

        Assert.Equal(1.01m, discount.Amount);
        Assert.Throws<InvalidOperationException>(() =>
            promotion.CalculateDiscount(new Money(10.05m, "VND"), now));
    }
}
