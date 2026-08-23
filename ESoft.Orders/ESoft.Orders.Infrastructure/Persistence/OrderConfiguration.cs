using ESoft.Orders.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Orders.Infrastructure.Persistence;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ShipToAddress).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContactEmail).HasMaxLength(320);
        builder.Property(x => x.ContactName).HasMaxLength(200);
        builder.Property(x => x.BillingAddress).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ShippingMethod).HasMaxLength(50).IsRequired();
        builder.Property(x => x.PaymentMethod).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ShippingTotal).HasPrecision(19, 4);
        builder.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
        builder.Ignore(x => x.Subtotal);
        builder.Ignore(x => x.DiscountTotal);
        builder.Ignore(x => x.TaxTotal);
        builder.Ignore(x => x.TotalAmount);
        builder.HasIndex(x => new { x.CustomerId, x.SubmittedAtUtc });
        builder.HasIndex(x => x.Status);
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.StatusHistory).WithOne().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.AppliedPromotions).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.AppliedPromotions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class AppliedPromotionSnapshotConfiguration : IEntityTypeConfiguration<AppliedPromotionSnapshot>
{
    public void Configure(EntityTypeBuilder<AppliedPromotionSnapshot> builder)
    { builder.ToTable("OrderPromotionSnapshots"); builder.HasKey(x => x.Id); builder.Property(x => x.Code).HasMaxLength(50).IsRequired(); builder.Property(x => x.Currency).HasMaxLength(3).IsRequired(); builder.Property(x => x.DiscountAmount).HasPrecision(19,4); builder.HasIndex(x => new { x.OrderId, x.PromotionId }); }
}

public sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("OrderLines");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Sku).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(19, 4);
        builder.Property(x => x.Discount).HasPrecision(19, 4);
        builder.Property(x => x.Tax).HasPrecision(19, 4);
        builder.HasIndex(x => x.PriceVersion);
        builder.Ignore(x => x.LineTotal);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_OrderLines_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_OrderLines_Amounts", "[UnitPrice] >= 0 AND [Discount] >= 0 AND [Tax] >= 0");
        });
    }
}

public sealed class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("OrderStatusHistory");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(x => new { x.OrderId, x.OccurredAtUtc });
    }
}

public sealed class OrderSubmissionRecordConfiguration : IEntityTypeConfiguration<OrderSubmissionRecord>
{
    public void Configure(EntityTypeBuilder<OrderSubmissionRecord> builder)
    {
        builder.ToTable("OrderSubmissions");
        builder.HasKey(x => new { x.CustomerId, x.IdempotencyKey });
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128);
        builder.Property(x => x.RequestFingerprint).HasMaxLength(64).IsUnicode(false);
        builder.Property(x => x.TotalAmount).HasPrecision(19, 4);
        builder.HasIndex(x => x.OrderId).IsUnique();
    }
}
