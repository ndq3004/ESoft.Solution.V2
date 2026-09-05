using ESoft.CRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.CRM.Infrastructure.Persistence.Configurations;

public sealed class WishlistMoveReceiptEntityConfiguration : IEntityTypeConfiguration<WishlistMoveReceipt>
{
    public void Configure(EntityTypeBuilder<WishlistMoveReceipt> builder)
    {
        builder.ToTable("WishlistMoveReceipts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(WishlistMoveReceipt.MaxIdempotencyKeyLength).IsRequired();
        builder.Property(x => x.ProductName).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Sku).HasMaxLength(100).IsUnicode(false).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(19, 4);
        builder.Property(x => x.CartSubtotal).HasPrecision(19, 4);
        builder.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false).IsRequired();
        builder.HasIndex(x => new { x.CustomerId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.CustomerId, x.WishlistItemId });
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
    }
}
