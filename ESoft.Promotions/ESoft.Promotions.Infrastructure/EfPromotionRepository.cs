using ESoft.Promotions.Domain;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace ESoft.Promotions.Infrastructure;

public sealed class EfPromotionRepository(PromotionDbContext db) : IPromotionRepository
{
    public async Task<Promotion?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var row = await db.Promotions.AsNoTracking().SingleOrDefaultAsync(x => x.Code == code, cancellationToken);
        return row is null ? null : ToDomain(row);
    }
    public async Task SaveAsync(Promotion promotion, CancellationToken cancellationToken = default)
    {
        var row = await db.Promotions.SingleOrDefaultAsync(x => x.Id == promotion.Id, cancellationToken);
        if (row is null) db.Promotions.Add(FromDomain(promotion)); else { var updated = FromDomain(promotion); row.IsActive = updated.IsActive; row.Version = updated.Version; row.ProductIdsJson = updated.ProductIdsJson; row.CategoriesJson = updated.CategoriesJson; row.CustomerIdsJson = updated.CustomerIdsJson; }
        await db.SaveChangesAsync(cancellationToken);
    }
    private static Promotion ToDomain(PromotionRecord x)
    {
        var promotion = new Promotion(x.Id, x.Code, (DiscountType)x.DiscountType, x.Value, x.MinimumSpend, x.Currency, x.StartsAt, x.EndsAt, x.UsageLimit, x.PerCustomerLimit,
            JsonSerializer.Deserialize<Guid[]>(x.ProductIdsJson) ?? [], JsonSerializer.Deserialize<string[]>(x.CategoriesJson) ?? [], JsonSerializer.Deserialize<Guid[]>(x.CustomerIdsJson) ?? []);
        promotion.RestoreState(x.IsActive, x.Version); return promotion;
    }
    private static PromotionRecord FromDomain(Promotion x) => new() { Id=x.Id, Code=x.Code, DiscountType=(int)x.DiscountType, Value=x.Value, MinimumSpend=x.MinimumSpend, Currency=x.Currency, StartsAt=x.StartsAt, EndsAt=x.EndsAt, UsageLimit=x.UsageLimit, PerCustomerLimit=x.PerCustomerLimit, IsActive=x.IsActive, Version=x.Version, ProductIdsJson=JsonSerializer.Serialize(x.ProductIds), CategoriesJson=JsonSerializer.Serialize(x.Categories), CustomerIdsJson=JsonSerializer.Serialize(x.CustomerIds) };
}
