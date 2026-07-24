using ESoft.Payments.Service.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Payments.Service.Infrastructure;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("Payments", t => t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0"));
        b.HasKey(x => x.Id); b.HasIndex(x => x.OrderId).IsUnique(); b.HasIndex(x => new { x.Provider, x.ProviderReference }).IsUnique();
        b.Property(x => x.Amount).HasPrecision(19, 4); b.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false);
        b.Property(x => x.Provider).HasMaxLength(50); b.Property(x => x.ProviderReference).HasMaxLength(200);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30); b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
        b.HasMany(x => x.Refunds).WithOne().HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.StatusHistory).WithOne().HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.Restrict);
        b.Navigation(x => x.Refunds).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> b)
    {
        b.ToTable("Refunds", t => t.HasCheckConstraint("CK_Refunds_Amount", "[Amount] > 0"));
        b.HasKey(x => x.Id); b.Property(x => x.Amount).HasPrecision(19, 4); b.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false);
        b.Property(x => x.ProviderReference).HasMaxLength(200); b.HasIndex(x => x.ProviderReference).IsUnique();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
    }
}

public sealed class PaymentStatusHistoryConfiguration : IEntityTypeConfiguration<PaymentStatusHistory>
{
    public void Configure(EntityTypeBuilder<PaymentStatusHistory> b)
    {
        b.ToTable("PaymentStatusHistory"); b.HasKey(x => x.Id); b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.HasIndex(x => new { x.PaymentId, x.OccurredAtUtc });
    }
}
