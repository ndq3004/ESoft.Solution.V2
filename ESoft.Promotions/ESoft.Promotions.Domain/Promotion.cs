using ESoft.Commerce.Primitives;

namespace ESoft.Promotions.Domain;

public enum DiscountType { Percentage, FixedAmount }

public sealed class Promotion
{
    public Promotion(Guid id, string code, DiscountType discountType, decimal value, decimal minimumSpend,
        string currency, DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        if (id == Guid.Empty) throw new ArgumentException("Promotion ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Promotion code is required.", nameof(code));
        if (value <= 0 || discountType == DiscountType.Percentage && value > 100) throw new ArgumentOutOfRangeException(nameof(value));
        if (minimumSpend < 0) throw new ArgumentOutOfRangeException(nameof(minimumSpend));
        if (endsAt <= startsAt) throw new ArgumentException("End time must be later than start time.", nameof(endsAt));
        Id = id;
        Code = code.Trim().ToUpperInvariant();
        DiscountType = discountType;
        Value = value;
        MinimumSpend = minimumSpend;
        Currency = new Currency(currency).Code;
        StartsAt = startsAt;
        EndsAt = endsAt;
    }

    public Guid Id { get; }
    public string Code { get; }
    public DiscountType DiscountType { get; }
    public decimal Value { get; }
    public decimal MinimumSpend { get; }
    public string Currency { get; }
    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset EndsAt { get; }

    public Money CalculateDiscount(Money subtotal, DateTimeOffset now)
    {
        if (!StringComparer.Ordinal.Equals(subtotal.Currency.Code, Currency))
            throw new InvalidOperationException($"Promotion '{Code}' only supports {Currency}.");
        if (subtotal.Amount < MinimumSpend || now < StartsAt || now >= EndsAt)
            return Money.Zero(subtotal.Currency);
        var discount = DiscountType == DiscountType.Percentage
            ? new Money(subtotal.Amount * Value / 100, subtotal.Currency)
            : new Money(Value, subtotal.Currency);
        return discount.Min(subtotal);
    }
}

public interface IPromotionRepository
{
    Task<Promotion?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task SaveAsync(Promotion promotion, CancellationToken cancellationToken = default);
}
