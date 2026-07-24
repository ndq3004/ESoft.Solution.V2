using ESoft.Inventory.Worker.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Inventory.Worker.Infrastructure;

public sealed class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> b)
    {
        b.ToTable("StockItems", t => t.HasCheckConstraint("CK_StockItems_Quantities", "[OnHandQuantity] >= 0 AND [ReservedQuantity] >= 0 AND [ReservedQuantity] <= [OnHandQuantity]"));
        b.HasKey(x => x.Id); b.Property(x => x.Sku).HasMaxLength(100).IsRequired(); b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
        b.Ignore(x => x.AvailableQuantity); b.HasIndex(x => x.Sku).IsUnique(); b.HasIndex(x => x.VariantId).IsUnique().HasFilter("[VariantId] IS NOT NULL"); b.HasIndex(x => x.ProductId);
        var products = new[] {
            ("6e19c91b-b5d6-4940-a3b9-a3bd25d370c1","AIR-KNIT-001"), ("f3941d9f-6d1a-424b-b587-d5f7271cc1ba","CITY-PACK-001"),
            ("11e7b71e-4b7b-4ce4-b678-9ddf38f3d03f","STUDIO-001"), ("fd916f11-f522-4bb0-a7dd-4cc540c077ba","TRAIL-001"),
            ("e541494f-109f-48a6-9fa3-e0fe03631f1d","LAMP-001"), ("1741d2e2-bd14-48c8-9ca2-a61a84a050d5","WATCH-001") };
        b.HasData(products.Select((x, i) => new { Id = Guid.Parse($"10000000-0000-0000-0000-{i + 1:000000000000}"), ProductId = Guid.Parse(x.Item1), VariantId = (Guid?)null, Sku = x.Item2, OnHandQuantity = 100, ReservedQuantity = 0, UpdatedAtUtc = DateTimeOffset.UnixEpoch, ConcurrencyVersion = 1L }));
    }
}

public sealed class InventoryReservationConfiguration : IEntityTypeConfiguration<InventoryReservation>
{
    public void Configure(EntityTypeBuilder<InventoryReservation> b)
    {
        b.ToTable("InventoryReservations"); b.HasKey(x => x.Id); b.HasIndex(x => x.OrderId).IsUnique();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30); b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
        b.HasMany(x => x.Lines).WithOne().HasForeignKey("ReservationId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class InventoryReservationLineConfiguration : IEntityTypeConfiguration<InventoryReservationLine>
{
    public void Configure(EntityTypeBuilder<InventoryReservationLine> b)
    {
        b.ToTable("InventoryReservationLines", t => t.HasCheckConstraint("CK_ReservationLines_Quantity", "[Quantity] > 0"));
        b.HasKey(x => x.Id); b.Property(x => x.Sku).HasMaxLength(100); b.Property(x => x.UnitPrice).HasPrecision(19, 4);
    }
}

public sealed class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> b)
    {
        b.ToTable("InventoryMovements"); b.HasKey(x => x.Id); b.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
        b.HasIndex(x => new { x.StockItemId, x.OccurredAtUtc }); b.HasIndex(x => x.OrderId);
    }
}
