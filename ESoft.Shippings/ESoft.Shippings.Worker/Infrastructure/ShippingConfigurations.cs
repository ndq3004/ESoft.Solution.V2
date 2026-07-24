using ESoft.Shippings.Worker.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Shippings.Worker.Infrastructure;

public sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> b)
    {
        b.ToTable("Shipments"); b.HasKey(x => x.Id); b.HasIndex(x => x.OrderId).IsUnique(); b.HasIndex(x => new { x.Carrier, x.TrackingReference }).IsUnique();
        b.Property(x => x.ShipToAddress).HasMaxLength(500); b.Property(x => x.Carrier).HasMaxLength(100);
        b.Property(x => x.ServiceLevel).HasMaxLength(100); b.Property(x => x.TrackingReference).HasMaxLength(200);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30); b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
        b.HasMany(x => x.StatusHistory).WithOne().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Packages).WithOne().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);
        b.Navigation(x => x.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Packages).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class ShipmentPackageConfiguration : IEntityTypeConfiguration<ShipmentPackage>
{
    public void Configure(EntityTypeBuilder<ShipmentPackage> b)
    {
        b.ToTable("ShipmentPackages"); b.HasKey(x => x.Id);
        b.Property(x => x.WeightKg).HasPrecision(10, 3); b.Property(x => x.LengthCm).HasPrecision(10, 2);
        b.Property(x => x.WidthCm).HasPrecision(10, 2); b.Property(x => x.HeightCm).HasPrecision(10, 2);
    }
}

public sealed class ShipmentStatusHistoryConfiguration : IEntityTypeConfiguration<ShipmentStatusHistory>
{
    public void Configure(EntityTypeBuilder<ShipmentStatusHistory> b)
    {
        b.ToTable("ShipmentStatusHistory"); b.HasKey(x => x.Id); b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.HasIndex(x => new { x.ShipmentId, x.OccurredAtUtc });
    }
}
