using ESoft.Products.Domain;
using ESoft.Products.Infrastructure.Auditing;
using ESoft.Products.Infrastructure.Availability;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Products.Infrastructure.Persistence;

public sealed class ProductsDbContext(DbContextOptions<ProductsDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> Variants => Set<ProductVariant>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<VariantAvailabilityProjection> VariantAvailability => Set<VariantAvailabilityProjection>();
    public DbSet<CatalogAuditRecord> CatalogAudit => Set<CatalogAuditRecord>();
    public DbSet<ProductCommandReceipt> ProductCommandReceipts => Set<ProductCommandReceipt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProductsDbContext).Assembly);
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
