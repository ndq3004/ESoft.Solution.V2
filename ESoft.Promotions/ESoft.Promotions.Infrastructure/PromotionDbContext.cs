using Microsoft.EntityFrameworkCore;

namespace ESoft.Promotions.Infrastructure;

public sealed class PromotionDbContext(DbContextOptions<PromotionDbContext> options) : DbContext(options)
{
    public DbSet<PromotionRecord> Promotions => Set<PromotionRecord>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PromotionRecord>(b => { b.ToTable("Promotions"); b.HasKey(x => x.Id); b.HasIndex(x => x.Code).IsUnique(); b.Property(x => x.Code).HasMaxLength(50).IsRequired(); b.Property(x => x.Currency).HasMaxLength(3).IsRequired(); b.Property(x => x.ProductIdsJson).HasColumnType("nvarchar(max)").IsRequired(); b.Property(x => x.CategoriesJson).HasColumnType("nvarchar(max)").IsRequired(); b.Property(x => x.CustomerIdsJson).HasColumnType("nvarchar(max)").IsRequired(); b.Property(x => x.Version).IsConcurrencyToken(); });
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
}
