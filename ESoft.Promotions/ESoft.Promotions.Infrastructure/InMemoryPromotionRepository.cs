using System.Collections.Concurrent;
using ESoft.Promotions.Domain;

namespace ESoft.Promotions.Infrastructure;

public sealed class InMemoryPromotionRepository : IPromotionRepository
{
    private readonly ConcurrentDictionary<string, Promotion> _promotions = new(StringComparer.OrdinalIgnoreCase);

    public Task<Promotion?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        _promotions.TryGetValue(code, out var promotion);
        return Task.FromResult(promotion);
    }

    public Task SaveAsync(Promotion promotion, CancellationToken cancellationToken = default)
    {
        _promotions[promotion.Code] = promotion;
        return Task.CompletedTask;
    }
}
