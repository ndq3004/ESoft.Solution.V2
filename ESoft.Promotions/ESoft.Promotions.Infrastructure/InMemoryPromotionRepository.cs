using System.Collections.Concurrent;
using ESoft.Promotions.Domain;

namespace ESoft.Promotions.Infrastructure;

public sealed class InMemoryPromotionRepository : IPromotionRepository
{
    private readonly ConcurrentDictionary<string, Promotion> _promotions = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(Guid PromotionId, Guid CustomerId, Guid OrderId), PromotionRedemption> _redemptions = new();
    private readonly object _gate = new();

    public Task<Promotion?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) { _promotions.TryGetValue(Promotion.NormalizeCode(code), out var promotion); return Task.FromResult(promotion); }
    public Task<IReadOnlyCollection<Promotion>> GetByCodesAsync(IEnumerable<string> codes, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyCollection<Promotion>>(codes.Select(Promotion.NormalizeCode).Distinct().Select(code => _promotions.TryGetValue(code, out var value) ? value : null).OfType<Promotion>().ToArray());
    public Task SaveAsync(Promotion promotion, CancellationToken cancellationToken = default) { _promotions[promotion.Code] = promotion; return Task.CompletedTask; }
    public Task<int> GetActiveUsageAsync(Guid promotionId, CancellationToken cancellationToken = default) => Task.FromResult(_redemptions.Values.Count(x => x.PromotionId == promotionId && x.Status is PromotionRedemptionStatus.Reserved or PromotionRedemptionStatus.Consumed));
    public Task<RedemptionAttempt> ReserveAsync(Promotion promotion, Guid customerId, Guid orderId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var key = (promotion.Id, customerId, orderId);
            if (_redemptions.TryGetValue(key, out var existing) && existing.Status is PromotionRedemptionStatus.Reserved or PromotionRedemptionStatus.Consumed) return Task.FromResult(new RedemptionAttempt(true, true));
            var active = _redemptions.Values.Where(x => x.PromotionId == promotion.Id && x.Status is PromotionRedemptionStatus.Reserved or PromotionRedemptionStatus.Consumed).ToArray();
            if (promotion.UsageLimit is { } limit && active.Length >= limit) return Task.FromResult(new RedemptionAttempt(false, false, "usage-exhausted"));
            if (promotion.PerCustomerLimit is { } customerLimit && active.Count(x => x.CustomerId == customerId) >= customerLimit) return Task.FromResult(new RedemptionAttempt(false, false, "customer-usage-exhausted"));
            _redemptions[key] = new PromotionRedemption(promotion.Id, customerId, orderId, PromotionRedemptionStatus.Reserved, now);
            return Task.FromResult(new RedemptionAttempt(true, false));
        }
    }
    public Task<bool> TransitionRedemptionAsync(Guid promotionId, Guid customerId, Guid orderId, PromotionRedemptionStatus status, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var key = (promotionId, customerId, orderId);
            if (!_redemptions.TryGetValue(key, out var current)) return Task.FromResult(false);
            if (current.Status == status) return Task.FromResult(true);
            if (current.Status == PromotionRedemptionStatus.Released && status == PromotionRedemptionStatus.Consumed) return Task.FromResult(false);
            _redemptions[key] = current with { Status = status, UpdatedAtUtc = now };
            return Task.FromResult(true);
        }
    }
}
