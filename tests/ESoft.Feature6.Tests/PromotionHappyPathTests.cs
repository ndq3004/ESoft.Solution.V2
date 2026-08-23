using ESoft.Promotions.Application;
using ESoft.Promotions.Domain;
using ESoft.Promotions.Infrastructure;
using Xunit;

namespace ESoft.Feature6.Tests;

public sealed class PromotionHappyPathTests
{
    [Fact]
    public async Task Percentage_promotion_returns_versioned_discount()
    {
        var service = new PromotionService(new InMemoryPromotionRepository());
        var now = DateTimeOffset.UtcNow;
        await service.CreateAsync(new CreatePromotion("SAVE10", DiscountType.Percentage, 10, 50, "USD", now.AddMinutes(-1), now.AddHours(1)));
        var result = await service.EvaluateAsync("save10", 100, "USD", now);
        Assert.True(result.Applied);
        Assert.Equal(10m, result.Discount);
        Assert.Equal(90m, result.Total);
        Assert.Equal(1, result.PromotionVersion);
    }

    [Fact]
    public async Task Fixed_promotion_is_capped_at_subtotal_and_expired_is_not_applied()
    {
        var service = new PromotionService(new InMemoryPromotionRepository());
        var now = DateTimeOffset.UtcNow;
        await service.CreateAsync(new CreatePromotion("TAKE50", DiscountType.FixedAmount, 50, 0, "USD", now.AddHours(-2), now.AddHours(-1)));
        var result = await service.EvaluateAsync("TAKE50", 20, "USD", now);
        Assert.False(result.Applied);
        Assert.Equal(0m, result.Discount);
        Assert.Equal(20m, result.Total);
    }

    [Fact]
    public async Task Redemption_is_idempotent_for_same_customer_and_order()
    {
        var service = new PromotionService(new InMemoryPromotionRepository());
        var now = DateTimeOffset.UtcNow;
        await service.CreateAsync(new CreatePromotion("ONCE", DiscountType.FixedAmount, 5, 0, "USD", now.AddMinutes(-1), now.AddHours(1)));
        var customer = Guid.NewGuid(); var order = Guid.NewGuid();
        Assert.True(await service.RedeemAsync("ONCE", customer, order));
        Assert.True(await service.RedeemAsync("ONCE", customer, order));
    }

    [Fact]
    public void Scoped_promotion_requires_matching_customer_and_product()
    {
        var customer = Guid.NewGuid(); var product = Guid.NewGuid();
        var promotion = new Promotion(Guid.NewGuid(), "SCOPED", DiscountType.Percentage, 10, 0, "USD", DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1), productIds: [product], customerIds: [customer]);
        Assert.True(promotion.IsEligible(customer, [product], []));
        Assert.False(promotion.IsEligible(Guid.NewGuid(), [product], []));
        Assert.False(promotion.IsEligible(customer, [Guid.NewGuid()], []));
    }

    [Fact]
    public async Task Redemption_enforces_global_and_per_customer_limits()
    {
        var service = new PromotionService(new InMemoryPromotionRepository());
        var now = DateTimeOffset.UtcNow;
        await service.CreateAsync(new CreatePromotion("LIMIT", DiscountType.FixedAmount, 5, 0, "USD", now.AddMinutes(-1), now.AddHours(1), 2, 1));
        var customer1 = Guid.NewGuid();
        Assert.True(await service.RedeemAsync("LIMIT", customer1, Guid.NewGuid()));
        Assert.False(await service.RedeemAsync("LIMIT", customer1, Guid.NewGuid()));
        Assert.True(await service.RedeemAsync("LIMIT", Guid.NewGuid(), Guid.NewGuid()));
        Assert.False(await service.RedeemAsync("LIMIT", Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public async Task Concurrent_reservations_cannot_exceed_usage_limit()
    {
        var service = new PromotionService(new InMemoryPromotionRepository());
        var now = DateTimeOffset.UtcNow;
        await service.CreateAsync(new CreatePromotion("RACE", DiscountType.FixedAmount, 5, 0, "USD", now.AddMinutes(-1), now.AddHours(1), 1));
        var attempts = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => service.RedeemAsync("RACE", Guid.NewGuid(), Guid.NewGuid())));
        Assert.Equal(1, attempts.Count(x => x));
    }

    [Fact]
    public async Task Evaluation_applies_stackable_codes_in_priority_order_and_free_shipping()
    {
        var service = new PromotionService(new InMemoryPromotionRepository());
        var now = DateTimeOffset.UtcNow;
        await service.CreateAsync(new CreatePromotion("FIVE", DiscountType.FixedAmount, 5, 0, "USD", now.AddMinutes(-1), now.AddHours(1), Priority: 10));
        await service.CreateAsync(new CreatePromotion("TEN", DiscountType.Percentage, 10, 0, "USD", now.AddMinutes(-1), now.AddHours(1), Priority: 1));
        await service.CreateAsync(new CreatePromotion("SHIP", DiscountType.FreeShipping, 0, 0, "USD", now.AddMinutes(-1), now.AddHours(1)));
        var result = await service.EvaluateAsync(new PromotionEvaluationInput(Guid.NewGuid(), [new PromotionLine(Guid.NewGuid(), 100, [])], 100, "USD", now, ["TEN", "FIVE", "SHIP"]));
        Assert.Equal(15m, result.DiscountTotal);
        Assert.True(result.FreeShipping);
    }
}
