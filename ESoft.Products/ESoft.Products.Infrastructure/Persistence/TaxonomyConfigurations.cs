using ESoft.Products.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Products.Infrastructure.Persistence;

public sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands");
        builder.HasKey(brand => brand.Id);
        builder.Property(brand => brand.Id).ValueGeneratedNever();
        builder.Property(brand => brand.DisplayName).HasMaxLength(250).IsRequired();
        builder.Property(brand => brand.NormalizedName).HasMaxLength(250).IsRequired();
        builder.HasIndex(brand => brand.NormalizedName).IsUnique();
    }
}

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(category => category.Id);
        builder.Property(category => category.Id).ValueGeneratedNever();
        builder.Property(category => category.DisplayName).HasMaxLength(250).IsRequired();
        builder.Property(category => category.NormalizedName).HasMaxLength(250).IsRequired();
        builder.HasIndex(category => new { category.ParentId, category.NormalizedName }).IsUnique().HasFilter(null);
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(category => category.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
