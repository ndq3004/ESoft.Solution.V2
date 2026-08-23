using ESoft.Commerce.Primitives;

namespace ESoft.Promotions.Domain;

public enum DiscountType { Percentage, FixedAmount, FreeShipping }
public enum PromotionRedemptionStatus { Reserved, Consumed, Released }

public sealed class Promotion
{
    public Promotion(Guid id, string code, DiscountType discountType, decimal value, decimal minimumSpend,
        string currency, DateTimeOffset startsAt, DateTimeOffset endsAt, int? usageLimit = null, int? perCustomerLimit = null,
        IEnumerable<Guid>? productIds = null, IEnumerable<string>? categories = null, IEnumerable<Guid>? customerIds = null,
        int priority = 0, bool stackable = true)
    {
        if (id == Guid.Empty) throw new ArgumentException("Promotion ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Promotion code is required.", nameof(code));
        if (discountType != DiscountType.FreeShipping && (value <= 0 || discountType == DiscountType.Percentage && value > 100)) throw new ArgumentOutOfRangeException(nameof(value));
        if (discountType == DiscountType.FreeShipping && value != 0) throw new ArgumentOutOfRangeException(nameof(value));
        if (minimumSpend < 0) throw new ArgumentOutOfRangeException(nameof(minimumSpend));
        if (endsAt <= startsAt) throw new ArgumentException("End time must be later than start time.", nameof(endsAt));
        if (usageLimit is <= 0 || perCustomerLimit is <= 0) throw new ArgumentOutOfRangeException(nameof(usageLimit));
        Id = id; Code = NormalizeCode(code); DiscountType = discountType; Value = value; MinimumSpend = minimumSpend;
        Currency = new Currency(currency).Code; StartsAt = startsAt; EndsAt = endsAt; UsageLimit = usageLimit; PerCustomerLimit = perCustomerLimit;
        ProductIds = (productIds ?? []).ToHashSet();
        Categories = (categories ?? []).Select(NormalizeCategory).Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        CustomerIds = (customerIds ?? []).ToHashSet(); Priority = priority; Stackable = stackable;
    }

    public Guid Id { get; }
    public int Version { get; private set; } = 1;
    public bool IsActive { get; private set; } = true;
    public int? UsageLimit { get; private set; }
    public int? PerCustomerLimit { get; private set; }
    public IReadOnlySet<Guid> ProductIds { get; private set; }
    public IReadOnlySet<string> Categories { get; private set; }
    public IReadOnlySet<Guid> CustomerIds { get; private set; }
    public int Priority { get; private set; }
    public bool Stackable { get; private set; }
    public string Code { get; }
    public DiscountType DiscountType { get; private set; }
    public decimal Value { get; private set; }
    public decimal MinimumSpend { get; private set; }
    public string Currency { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }

    public Money CalculateDiscount(Money subtotal, DateTimeOffset now, int currentUsage = 0)
    {
        if (!StringComparer.Ordinal.Equals(subtotal.Currency.Code, Currency)) throw new InvalidOperationException($"Promotion '{Code}' only supports {Currency}.");
        if (!IsActive || subtotal.Amount < MinimumSpend || now < StartsAt || now >= EndsAt || UsageLimit is { } limit && currentUsage >= limit || DiscountType == DiscountType.FreeShipping) return Money.Zero(subtotal.Currency);
        var discount = DiscountType == DiscountType.Percentage ? new Money(decimal.Round(subtotal.Amount * Value / 100, 4, MidpointRounding.ToEven), subtotal.Currency) : new Money(Value, subtotal.Currency);
        return discount.Min(subtotal);
    }

    public bool IsCurrentlyEligible(Guid? customerId, IEnumerable<Guid> productIds, IEnumerable<string> categories, Money subtotal, DateTimeOffset now, int currentUsage, out string? reason)
    {
        if (!StringComparer.Ordinal.Equals(subtotal.Currency.Code, Currency)) { reason = "currency-mismatch"; return false; }
        if (!IsActive) { reason = "inactive"; return false; }
        if (now < StartsAt) { reason = "not-started"; return false; }
        if (now >= EndsAt) { reason = "expired"; return false; }
        if (subtotal.Amount < MinimumSpend) { reason = "minimum-spend"; return false; }
        if (UsageLimit is { } limit && currentUsage >= limit) { reason = "usage-exhausted"; return false; }
        if (!IsEligible(customerId, productIds, categories)) { reason = "scope-ineligible"; return false; }
        reason = null; return true;
    }

    public void Update(DiscountType discountType, decimal value, decimal minimumSpend, string currency, DateTimeOffset startsAt, DateTimeOffset endsAt,
        int? usageLimit, int? perCustomerLimit, IEnumerable<Guid>? productIds, IEnumerable<string>? categories, IEnumerable<Guid>? customerIds, int priority, bool stackable)
    {
        var replacement = new Promotion(Id, Code, discountType, value, minimumSpend, currency, startsAt, endsAt, usageLimit, perCustomerLimit, productIds, categories, customerIds, priority, stackable);
        DiscountType = replacement.DiscountType; Value = replacement.Value; MinimumSpend = replacement.MinimumSpend; Currency = replacement.Currency; StartsAt = replacement.StartsAt; EndsAt = replacement.EndsAt;
        UsageLimit = replacement.UsageLimit; PerCustomerLimit = replacement.PerCustomerLimit; ProductIds = replacement.ProductIds; Categories = replacement.Categories; CustomerIds = replacement.CustomerIds; Priority = replacement.Priority; Stackable = replacement.Stackable; Version++;
    }
    public void Activate() { if (!IsActive) { IsActive = true; Version++; } }
    public void Deactivate() { if (IsActive) { IsActive = false; Version++; } }
    public void RestoreState(bool isActive, int version) { IsActive = isActive; Version = version; }
    public bool IsEligible(Guid? customerId, IEnumerable<Guid> productIds, IEnumerable<string> categories)
    {
        if (CustomerIds.Count > 0 && (customerId is not { } id || !CustomerIds.Contains(id))) return false;
        var products = productIds.ToHashSet(); var categorySet = categories.Select(NormalizeCategory).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return (ProductIds.Count == 0 || ProductIds.Overlaps(products)) && (Categories.Count == 0 || Categories.Overlaps(categorySet));
    }
    public static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
    private static string NormalizeCategory(string category) => category.Trim().ToUpperInvariant();
}

public sealed record PromotionRedemption(Guid PromotionId, Guid CustomerId, Guid OrderId, PromotionRedemptionStatus Status, DateTimeOffset UpdatedAtUtc);
public sealed record RedemptionAttempt(bool Succeeded, bool AlreadyReserved, string? RejectionReason = null);

public interface IPromotionRepository
{
    Task<Promotion?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Promotion>> GetByCodesAsync(IEnumerable<string> codes, CancellationToken cancellationToken = default);
    Task SaveAsync(Promotion promotion, CancellationToken cancellationToken = default);
    Task<RedemptionAttempt> ReserveAsync(Promotion promotion, Guid customerId, Guid orderId, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<bool> TransitionRedemptionAsync(Guid promotionId, Guid customerId, Guid orderId, PromotionRedemptionStatus status, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<int> GetActiveUsageAsync(Guid promotionId, CancellationToken cancellationToken = default);
}
