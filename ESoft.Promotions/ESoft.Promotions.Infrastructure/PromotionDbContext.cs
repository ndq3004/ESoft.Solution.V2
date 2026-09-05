using Microsoft.EntityFrameworkCore;
using ESoft.Promotions.Domain;

namespace ESoft.Promotions.Infrastructure;

public sealed class PromotionDbContext(DbContextOptions<PromotionDbContext> options) : DbContext(options)
{
    public DbSet<PromotionRecord> Promotions => Set<PromotionRecord>();
    public DbSet<PromotionRedemptionRecord> Redemptions => Set<PromotionRedemptionRecord>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PromotionRecord>(b => { b.ToTable("Promotions"); b.HasKey(x => x.Id); b.HasIndex(x => x.Code).IsUnique(); b.Property(x => x.Code).HasMaxLength(50).IsRequired(); b.Property(x => x.Value).HasPrecision(18, 2); b.Property(x => x.MinimumSpend).HasPrecision(18, 2); b.Property(x => x.Currency).HasMaxLength(3).IsRequired(); b.Property(x => x.ProductIdsJson).HasColumnType("nvarchar(max)").IsRequired(); b.Property(x => x.CategoriesJson).HasColumnType("nvarchar(max)").IsRequired(); b.Property(x => x.CustomerIdsJson).HasColumnType("nvarchar(max)").IsRequired(); b.Property(x => x.Version).IsConcurrencyToken(); });
        modelBuilder.Entity<PromotionRedemptionRecord>(b => { b.ToTable("PromotionRedemptions"); b.HasKey(x => x.Id); b.HasIndex(x => new { x.PromotionId, x.CustomerId, x.OrderId }).IsUnique(); b.HasIndex(x => new { x.PromotionId, x.Status }); });
    }
}

public sealed class PromotionRecord
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public int DiscountType { get; set; }
    public decimal Value { get; set; }
    public decimal MinimumSpend { get; set; }
    public string Currency { get; set; } = string.Empty;
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public int? UsageLimit { get; set; }
    public int? PerCustomerLimit { get; set; }
    public bool IsActive { get; set; }
    public int Version { get; set; }
    public string ProductIdsJson { get; set; } = "[]";
    public string CategoriesJson { get; set; } = "[]";
    public string CustomerIdsJson { get; set; } = "[]";
    public int Priority { get; set; }
    public bool Stackable { get; set; } = true;
}

public sealed class PromotionRedemptionRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PromotionId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid OrderId { get; set; }
    public PromotionRedemptionStatus Status { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}
