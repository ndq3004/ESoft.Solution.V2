namespace ESoft.Promotions.Domain;

public enum DiscountType { Percentage, FixedAmount }

public sealed class Promotion
{
    public Promotion(Guid id, string code, DiscountType discountType, decimal value, decimal minimumSpend, DateTimeOffset startsAt, DateTimeOffset endsAt)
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
        StartsAt = startsAt;
        EndsAt = endsAt;
    }

    public Guid Id { get; }
    public string Code { get; }
    public DiscountType DiscountType { get; }
    public decimal Value { get; }
    public decimal MinimumSpend { get; }
    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset EndsAt { get; }

    public decimal CalculateDiscount(decimal subtotal, DateTimeOffset now)
    {
        if (subtotal < MinimumSpend || now < StartsAt || now >= EndsAt) return 0;
        var discount = DiscountType == DiscountType.Percentage ? subtotal * Value / 100 : Value;
        return Math.Round(Math.Min(discount, subtotal), 2, MidpointRounding.AwayFromZero);
    }
}

public interface IPromotionRepository
{
    Task<Promotion?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task SaveAsync(Promotion promotion, CancellationToken cancellationToken = default);
}
