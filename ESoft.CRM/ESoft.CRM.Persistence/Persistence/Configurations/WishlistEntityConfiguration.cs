using ESoft.CRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.CRM.Infrastructure.Persistence.Configurations;

public sealed class WishlistEntityConfiguration : IEntityTypeConfiguration<Wishlist>
{
    public void Configure(EntityTypeBuilder<Wishlist> builder)
    {
        builder.ToTable("Wishlists");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(Wishlist.MaxNameLength).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(Wishlist.MaxNameLength).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => new { x.CustomerId, x.NormalizedName }).IsUnique();
        builder.HasIndex(x => x.CustomerId);
        builder.HasIndex(x => new { x.CustomerId, x.IsDefault }).IsUnique().HasFilter("[IsDefault] = 1");
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.WishlistId).OnDelete(DeleteBehavior.Cascade);
    }
}
