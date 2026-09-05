using ESoft.CRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.CRM.Infrastructure.Persistence.Configurations;

public sealed class WishlistItemEntityConfiguration : IEntityTypeConfiguration<WishlistItem>
{
    public void Configure(EntityTypeBuilder<WishlistItem> builder)
    {
        builder.ToTable("WishlistItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.LastObservedUnitPrice).HasPrecision(19, 4);
        builder.Property(x => x.LastObservedCurrency).HasMaxLength(3).IsUnicode(false);
        builder.HasIndex(x => new { x.WishlistId, x.VariantId }).IsUnique();
        builder.HasIndex(x => x.VariantId);
    }
}
