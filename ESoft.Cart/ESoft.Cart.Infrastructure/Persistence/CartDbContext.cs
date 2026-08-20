using Microsoft.EntityFrameworkCore;

namespace ESoft.Cart.Infrastructure.Persistence;

public sealed class CartDbContext(DbContextOptions<CartDbContext> options) : DbContext(options)
{
    public DbSet<CartRecord> Carts => Set<CartRecord>();
    public DbSet<CartLineRecord> CartLines => Set<CartLineRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CartRecord>(builder =>
        {
            builder.ToTable("Carts");
            builder.HasKey(cart => cart.CustomerId);
            builder.Property(cart => cart.Version).IsConcurrencyToken();
            builder.Property(cart => cart.UpdatedAtUtc).IsRequired();
            builder.HasMany(cart => cart.Lines).WithOne().HasForeignKey(line => line.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CartLineRecord>(builder =>
        {
            builder.ToTable("CartLines");
            builder.HasKey(line => new { line.CustomerId, line.VariantId });
            builder.Property(line => line.Sku).HasMaxLength(100).IsRequired();
            builder.Property(line => line.ProductName).HasMaxLength(250).IsRequired();
            builder.Property(line => line.Currency).HasMaxLength(3).IsUnicode(false).IsRequired();
            builder.Property(line => line.UnitPrice).HasPrecision(19, 4);
            builder.HasIndex(line => line.ProductId);
        });
    }
}

public sealed class CartRecord
{
    public Guid CustomerId { get; set; }
    public long Version { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public List<CartLineRecord> Lines { get; set; } = [];
}

public sealed class CartLineRecord
{
    public Guid CustomerId { get; set; }
    public Guid ProductId { get; set; }
    public Guid VariantId { get; set; }
    public string Sku { get; set; } = null!;
    public string ProductName { get; set; } = null!;
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = null!;
    public Guid PriceVersion { get; set; }
    public DateTimeOffset QuotedAtUtc { get; set; }
    public int Quantity { get; set; }
}
