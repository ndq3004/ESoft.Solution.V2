using ESoft.Commerce.Primitives;
using ESoft.Promotions.Domain;

namespace ESoft.Promotions.Application;

public sealed class PromotionService(IPromotionRepository repository)
{
    public async Task<Promotion> CreateAsync(CreatePromotion input, CancellationToken cancellationToken = default)
    {
        if (await repository.GetByCodeAsync(input.Code.Trim().ToUpperInvariant(), cancellationToken) is not null)
            throw new InvalidOperationException("Promotion code already exists.");
        var promotion = new Promotion(Guid.NewGuid(), input.Code, input.DiscountType, input.Value,
            input.MinimumSpend, input.Currency, input.StartsAt, input.EndsAt);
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
            total.Currency.Code, now, promotion is not null && discount.Amount > 0);
    }
}

public sealed record CreatePromotion(string Code, DiscountType DiscountType, decimal Value,
    decimal MinimumSpend, string Currency, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
public sealed record DiscountResult(string Code, decimal Discount, decimal Total, string Currency,
    DateTimeOffset CalculationTimeUtc, bool Applied);
