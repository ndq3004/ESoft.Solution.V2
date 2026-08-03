using ESoft.Products.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Products.Infrastructure.Persistence;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).ValueGeneratedNever();
        builder.Property(product => product.Name).HasMaxLength(250).IsRequired();
        builder.Property(product => product.Description).HasMaxLength(4000).IsRequired();
        builder.Property(product => product.Rating).HasPrecision(4, 2);
        builder.Property(product => product.IsActive);
        builder.Property(product => product.Lifecycle).HasConversion<string>().HasMaxLength(30);
        builder.Property(product => product.CreatedAtUtc);
        builder.Property(product => product.UpdatedAtUtc);
        builder.Property(product => product.PublishedAtUtc);
        builder.Property(product => product.Version).IsConcurrencyToken();

        builder.Ignore(product => product.Category);
        builder.Ignore(product => product.Brand);
        builder.Ignore(product => product.BrandIsActive);
        builder.Ignore(product => product.PrimaryImageUri);
        builder.Ignore(product => product.DefaultVariant);
        builder.Ignore(product => product.Sku);
        builder.Ignore(product => product.Price);
        builder.Ignore(product => product.Currency);
        builder.Ignore(product => product.InStock);
        builder.Ignore(product => product.Variants);
        builder.Ignore(product => product.OptionDefinitions);
        builder.Ignore(product => product.Categories);
        builder.Ignore(product => product.Images);
        builder.Ignore(product => product.Attributes);

        builder.HasOne<Brand>("_brand")
            .WithMany()
            .HasForeignKey(product => product.BrandId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation("_brand").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(product => product.PrimaryCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany<Category>("_categories")
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "ProductCategories",
                right => right.HasOne<Category>().WithMany().HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict),
                left => left.HasOne<Product>().WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Cascade),
                join =>
                {
                    join.ToTable("ProductCategories");
                    join.HasKey("ProductId", "CategoryId");
                });
        builder.Navigation("_categories").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany<ProductVariant>("_variants")
            .WithOne()
            .HasForeignKey("ProductId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation("_variants").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany<ProductOptionDefinition>("_optionDefinitions", options =>
        {
            options.ToTable("ProductOptionDefinitions");
            options.WithOwner().HasForeignKey("ProductId");
            options.HasKey("ProductId", nameof(ProductOptionDefinition.Id));
            options.Property(option => option.Id).ValueGeneratedNever();
            options.Property(option => option.Key).HasMaxLength(100).IsUnicode(false).IsRequired();
            options.Property(option => option.DisplayName).HasMaxLength(250).IsRequired();
            options.Property(option => option.DisplayOrder);
            options.HasIndex("ProductId", nameof(ProductOptionDefinition.Key)).IsUnique();
        });
        builder.Navigation("_optionDefinitions").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany<CatalogImage>("_images", images =>
        {
            images.ToTable("ProductImages");
            images.WithOwner().HasForeignKey("ProductId");
            images.HasKey("ProductId", nameof(CatalogImage.Id));
            images.Property(image => image.Id).ValueGeneratedNever();
            images.Property(image => image.AssetUri).HasMaxLength(2048).IsRequired();
            images.Property(image => image.AltText).HasMaxLength(500).IsRequired();
            images.Property(image => image.DisplayOrder);
            images.Property(image => image.ContentType).HasMaxLength(100);
            images.Property(image => image.Width);
            images.Property(image => image.Height);
        });
        builder.Navigation("_images").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany<ProductAttribute>("_attributes", attributes =>
        {
            attributes.ToTable("ProductAttributes");
            attributes.WithOwner().HasForeignKey("ProductId");
            attributes.HasKey("ProductId", nameof(ProductAttribute.NormalizedKey));
            attributes.Property(attribute => attribute.Key).HasMaxLength(100).IsRequired();
            attributes.Property(attribute => attribute.NormalizedKey)
                .HasMaxLength(100)
                .IsUnicode(false)
                .IsRequired();
            attributes.Property(attribute => attribute.Value).HasMaxLength(1000).IsRequired();
            attributes.HasIndex("ProductId", nameof(ProductAttribute.NormalizedKey)).IsUnique();
        });
        builder.Navigation("_attributes").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("Variants");
        builder.HasKey(variant => variant.Id);
        builder.Property(variant => variant.Id).ValueGeneratedNever();
        builder.Property(variant => variant.Sku)
            .HasConversion(sku => sku.Value, value => new Sku(value))
            .HasMaxLength(100)
            .IsUnicode(false)
            .IsRequired();
        builder.Property(variant => variant.OptionCombinationFingerprint)
            .HasMaxLength(64)
            .IsUnicode(false)
            .IsRequired();
        builder.Property(variant => variant.IsActive);
        builder.Property(variant => variant.InStock);
        builder.Property<Guid>("ProductId").IsRequired();
        builder.HasIndex(variant => variant.Sku).IsUnique();
        builder.HasIndex("ProductId", nameof(ProductVariant.OptionCombinationFingerprint)).IsUnique();
        builder.Ignore(variant => variant.OptionValues);
        builder.Ignore(variant => variant.Prices);
        builder.Ignore(variant => variant.Images);

        builder.OwnsMany<VariantOptionValue>("_optionValues", values =>
        {
            values.ToTable("VariantOptionValues");
            values.WithOwner().HasForeignKey("VariantId");
            values.HasKey("VariantId", nameof(VariantOptionValue.OptionDefinitionId));
            values.Property(value => value.OptionDefinitionId).ValueGeneratedNever();
            values.Property(value => value.Value).HasMaxLength(250).IsRequired();
        });
        builder.Navigation("_optionValues").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany<CatalogPrice>("_prices", prices =>
        {
            prices.ToTable("CatalogPrices");
            prices.WithOwner().HasForeignKey("VariantId");
            prices.HasKey("VariantId", nameof(CatalogPrice.Id));
            prices.Property(price => price.Id).ValueGeneratedNever();
            prices.Ignore(price => price.UnitPrice);
            prices.Property<decimal>("Amount").HasPrecision(19, 4);
            prices.Property<string>("CurrencyCode").HasColumnName("Currency").HasMaxLength(3).IsUnicode(false).IsRequired();
            prices.Property(price => price.EffectiveFromUtc);
            prices.Property(price => price.EffectiveToUtc);
            prices.HasIndex("VariantId", nameof(CatalogPrice.EffectiveFromUtc));
            prices.ToTable(table => table.HasCheckConstraint("CK_CatalogPrices_Amount", "[Amount] >= 0"));
        });
        builder.Navigation("_prices").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany<CatalogImage>("_images", images =>
        {
            images.ToTable("VariantImages");
            images.WithOwner().HasForeignKey("VariantId");
            images.HasKey("VariantId", nameof(CatalogImage.Id));
            images.Property(image => image.Id).ValueGeneratedNever();
            images.Property(image => image.AssetUri).HasMaxLength(2048).IsRequired();
            images.Property(image => image.AltText).HasMaxLength(500).IsRequired();
            images.Property(image => image.DisplayOrder);
            images.Property(image => image.ContentType).HasMaxLength(100);
            images.Property(image => image.Width);
            images.Property(image => image.Height);
        });
        builder.Navigation("_images").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
