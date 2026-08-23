using ESoft.Commerce.Primitives;
using ESoft.Promotions.Domain;

namespace ESoft.Promotions.Application;

public sealed class PromotionService(IPromotionRepository repository)
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<(Guid PromotionId, string Key), byte> _redemptions = new();
    private readonly object _redemptionGate = new();
    public async Task<Promotion> CreateAsync(CreatePromotion input, CancellationToken cancellationToken = default)
    {
        if (await repository.GetByCodeAsync(input.Code.Trim().ToUpperInvariant(), cancellationToken) is not null)
            throw new InvalidOperationException("Promotion code already exists.");
        var promotion = new Promotion(Guid.NewGuid(), input.Code, input.DiscountType, input.Value,
            input.MinimumSpend, input.Currency, input.StartsAt, input.EndsAt, input.UsageLimit, input.PerCustomerLimit);
        await repository.SaveAsync(promotion, cancellationToken);
        return promotion;
    }

    public async Task<DiscountResult> EvaluateAsync(string code, decimal subtotal, string currency,
        DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        if (subtotal < 0) throw new ArgumentOutOfRangeException(nameof(subtotal));
        var promotion = await repository.GetByCodeAsync(code.Trim().ToUpperInvariant(), cancellationToken);
        var subtotalMoney = new Money(subtotal, new Currency(currency));
        var discount = promotion?.CalculateDiscount(subtotalMoney, now) ?? Money.Zero(subtotalMoney.Currency);
        var total = subtotalMoney - discount;
        return new DiscountResult(code.Trim().ToUpperInvariant(), discount.Amount, total.Amount,
            total.Currency.Code, now, promotion is not null && discount.Amount > 0, promotion?.Id, promotion?.Version);
    }

    public async Task<bool> RedeemAsync(string code, Guid customerId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var promotion = await repository.GetByCodeAsync(code.Trim().ToUpperInvariant(), cancellationToken);
        if (promotion is null || !promotion.IsActive) return false;
        var key = (promotion.Id, $"{customerId:N}:{orderId:N}");
        lock (_redemptionGate)
        {
            if (_redemptions.ContainsKey(key)) return false;
            var used = _redemptions.Keys.Count(x => x.PromotionId == promotion.Id);
            if (promotion.UsageLimit is { } limit && used >= limit) return false;
            var customerUsed = _redemptions.Keys.Count(x => x.PromotionId == promotion.Id && x.Key.StartsWith($"{customerId:N}:", StringComparison.Ordinal));
            if (promotion.PerCustomerLimit is { } perCustomer && customerUsed >= perCustomer) return false;
            return _redemptions.TryAdd(key, 0);
        }
    }

    public async Task<Promotion?> SetActiveAsync(string code, bool active, CancellationToken cancellationToken = default)
    {
        var promotion = await repository.GetByCodeAsync(code.Trim().ToUpperInvariant(), cancellationToken);
        if (promotion is null) return null;
        if (active) promotion.Activate(); else promotion.Deactivate();
        await repository.SaveAsync(promotion, cancellationToken);
        return promotion;
    }

    public async Task<DiscountResult> EvaluateAsync(string code, decimal subtotal, string currency, DateTimeOffset now,
        Guid? customerId, IEnumerable<Guid> productIds, IEnumerable<string> categories, CancellationToken cancellationToken = default)
    {
        var result = await EvaluateAsync(code, subtotal, currency, now, cancellationToken);
        var promotion = await repository.GetByCodeAsync(code.Trim().ToUpperInvariant(), cancellationToken);
        return promotion is not null && !promotion.IsEligible(customerId, productIds, categories)
            ? result with { Discount = 0, Total = subtotal, Applied = false }
            : result;
    }
}

public sealed record CreatePromotion(string Code, DiscountType DiscountType, decimal Value,
    decimal MinimumSpend, string Currency, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int? UsageLimit = null, int? PerCustomerLimit = null);
public sealed record DiscountResult(string Code, decimal Discount, decimal Total, string Currency,
    DateTimeOffset CalculationTimeUtc, bool Applied, Guid? PromotionId = null, int? PromotionVersion = null);
