using System.Data;
using System.Text.Json;
using ESoft.Promotions.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Promotions.Infrastructure;

public sealed class EfPromotionRepository(PromotionDbContext db) : IPromotionRepository
{
    public async Task<Promotion?> GetByCodeAsync(string code, CancellationToken ct = default) => (await db.Promotions.AsNoTracking().SingleOrDefaultAsync(x => x.Code == Promotion.NormalizeCode(code), ct)) is { } row ? ToDomain(row) : null;
    public async Task<IReadOnlyCollection<Promotion>> GetByCodesAsync(IEnumerable<string> codes, CancellationToken ct = default)
    {
        var normalized = codes.Select(Promotion.NormalizeCode).Distinct().ToArray();
        return (await db.Promotions.AsNoTracking().Where(x => normalized.Contains(x.Code)).ToListAsync(ct)).Select(ToDomain).ToArray();
    }
    public async Task SaveAsync(Promotion promotion, CancellationToken ct = default)
    {
        var row = await db.Promotions.SingleOrDefaultAsync(x => x.Id == promotion.Id, ct);
        if (row is null) db.Promotions.Add(FromDomain(promotion)); else Copy(FromDomain(promotion), row);
        await db.SaveChangesAsync(ct);
    }
    public Task<int> GetActiveUsageAsync(Guid promotionId, CancellationToken ct = default) => db.Redemptions.CountAsync(x => x.PromotionId == promotionId && (x.Status == PromotionRedemptionStatus.Reserved || x.Status == PromotionRedemptionStatus.Consumed), ct);
    public async Task<RedemptionAttempt> ReserveAsync(Promotion promotion, Guid customerId, Guid orderId, DateTimeOffset now, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var existing = await db.Redemptions.SingleOrDefaultAsync(x => x.PromotionId == promotion.Id && x.CustomerId == customerId && x.OrderId == orderId, ct);
        if (existing is not null && existing.Status is PromotionRedemptionStatus.Reserved or PromotionRedemptionStatus.Consumed)
        {
            await transaction.CommitAsync(ct); return new RedemptionAttempt(true, true);
        }
        var active = db.Redemptions.Where(x => x.PromotionId == promotion.Id && (x.Status == PromotionRedemptionStatus.Reserved || x.Status == PromotionRedemptionStatus.Consumed));
        if (promotion.UsageLimit is { } limit && await active.CountAsync(ct) >= limit) return new RedemptionAttempt(false, false, "usage-exhausted");
        if (promotion.PerCustomerLimit is { } customerLimit && await active.CountAsync(x => x.CustomerId == customerId, ct) >= customerLimit) return new RedemptionAttempt(false, false, "customer-usage-exhausted");
        if (existing is null) db.Redemptions.Add(new PromotionRedemptionRecord { PromotionId = promotion.Id, CustomerId = customerId, OrderId = orderId, Status = PromotionRedemptionStatus.Reserved, UpdatedAtUtc = now });
        else { existing.Status = PromotionRedemptionStatus.Reserved; existing.UpdatedAtUtc = now; }
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return new RedemptionAttempt(true, false);
    }
    public async Task<bool> TransitionRedemptionAsync(Guid promotionId, Guid customerId, Guid orderId, PromotionRedemptionStatus status, DateTimeOffset now, CancellationToken ct = default)
    {
        var record = await db.Redemptions.SingleOrDefaultAsync(x => x.PromotionId == promotionId && x.CustomerId == customerId && x.OrderId == orderId, ct);
        if (record is null || record.Status == PromotionRedemptionStatus.Released && status == PromotionRedemptionStatus.Consumed) return false;
        if (record.Status != status) { record.Status = status; record.UpdatedAtUtc = now; await db.SaveChangesAsync(ct); }
        return true;
    }
    private static Promotion ToDomain(PromotionRecord x)
    {
        var promotion = new Promotion(x.Id, x.Code, (DiscountType)x.DiscountType, x.Value, x.MinimumSpend, x.Currency, x.StartsAt, x.EndsAt, x.UsageLimit, x.PerCustomerLimit,
            JsonSerializer.Deserialize<Guid[]>(x.ProductIdsJson) ?? [], JsonSerializer.Deserialize<string[]>(x.CategoriesJson) ?? [], JsonSerializer.Deserialize<Guid[]>(x.CustomerIdsJson) ?? [], x.Priority, x.Stackable);
        promotion.RestoreState(x.IsActive, x.Version); return promotion;
    }
    private static PromotionRecord FromDomain(Promotion x) => new() { Id=x.Id, Code=x.Code, DiscountType=(int)x.DiscountType, Value=x.Value, MinimumSpend=x.MinimumSpend, Currency=x.Currency, StartsAt=x.StartsAt, EndsAt=x.EndsAt, UsageLimit=x.UsageLimit, PerCustomerLimit=x.PerCustomerLimit, IsActive=x.IsActive, Version=x.Version, ProductIdsJson=JsonSerializer.Serialize(x.ProductIds), CategoriesJson=JsonSerializer.Serialize(x.Categories), CustomerIdsJson=JsonSerializer.Serialize(x.CustomerIds), Priority=x.Priority, Stackable=x.Stackable };
    private static void Copy(PromotionRecord source, PromotionRecord target)
    {
        target.DiscountType=source.DiscountType; target.Value=source.Value; target.MinimumSpend=source.MinimumSpend; target.Currency=source.Currency; target.StartsAt=source.StartsAt; target.EndsAt=source.EndsAt; target.UsageLimit=source.UsageLimit; target.PerCustomerLimit=source.PerCustomerLimit; target.IsActive=source.IsActive; target.Version=source.Version; target.ProductIdsJson=source.ProductIdsJson; target.CategoriesJson=source.CategoriesJson; target.CustomerIdsJson=source.CustomerIdsJson; target.Priority=source.Priority; target.Stackable=source.Stackable;
    }
}
