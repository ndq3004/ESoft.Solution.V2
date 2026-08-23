using ESoft.Commerce.Primitives;

namespace ESoft.Promotions.Domain;

public enum DiscountType { Percentage, FixedAmount }

public sealed class Promotion
{
    public Promotion(Guid id, string code, DiscountType discountType, decimal value, decimal minimumSpend,
        string currency, DateTimeOffset startsAt, DateTimeOffset endsAt, int? usageLimit = null, int? perCustomerLimit = null,
        IEnumerable<Guid>? productIds = null, IEnumerable<string>? categories = null, IEnumerable<Guid>? customerIds = null,
        int priority = 0, bool stackable = true)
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
        if (usageLimit is <= 0 || perCustomerLimit is <= 0) throw new ArgumentOutOfRangeException(nameof(usageLimit));
        UsageLimit = usageLimit;
        PerCustomerLimit = perCustomerLimit;
        ProductIds = (productIds ?? []).ToHashSet();
        Categories = (categories ?? []).Select(x => x.Trim().ToUpperInvariant()).Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        CustomerIds = (customerIds ?? []).ToHashSet();
        Priority = priority;
        Stackable = stackable;
    }

    public Guid Id { get; }
    public int Version { get; private set; } = 1;
    public bool IsActive { get; private set; } = true;
    public int? UsageLimit { get; }
    public int? PerCustomerLimit { get; }
    public IReadOnlySet<Guid> ProductIds { get; }
    public IReadOnlySet<string> Categories { get; }
    public IReadOnlySet<Guid> CustomerIds { get; }
    public int Priority { get; }
    public bool Stackable { get; }
    public string Code { get; }
    public DiscountType DiscountType { get; }
    public decimal Value { get; }
    public decimal MinimumSpend { get; }
    public string Currency { get; }
    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset EndsAt { get; }

    public Money CalculateDiscount(Money subtotal, DateTimeOffset now, int currentUsage = 0)
    {
        if (!StringComparer.Ordinal.Equals(subtotal.Currency.Code, Currency))
            throw new InvalidOperationException($"Promotion '{Code}' only supports {Currency}.");
        if (!IsActive || subtotal.Amount < MinimumSpend || now < StartsAt || now >= EndsAt || UsageLimit is { } limit && currentUsage >= limit)
            return Money.Zero(subtotal.Currency);
        var discount = DiscountType == DiscountType.Percentage
            ? new Money(subtotal.Amount * Value / 100, subtotal.Currency)
            : new Money(Value, subtotal.Currency);
        return discount.Min(subtotal);
    }

    public void Activate() { IsActive = true; Version++; }
    public void Deactivate() { IsActive = false; Version++; }
    public void RestoreState(bool isActive, int version) { IsActive = isActive; Version = version; }
    public bool IsEligible(Guid? customerId, IEnumerable<Guid> productIds, IEnumerable<string> categories)
    {
        if (CustomerIds.Count > 0 && (customerId is not { } id || !CustomerIds.Contains(id))) return false;
        var products = productIds.ToHashSet();
        var categorySet = categories.Select(x => x.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return (ProductIds.Count == 0 || ProductIds.Overlaps(products)) && (Categories.Count == 0 || Categories.Overlaps(categorySet));
    }
}

public interface IPromotionRepository
{
    Task<Promotion?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task SaveAsync(Promotion promotion, CancellationToken cancellationToken = default);
}
