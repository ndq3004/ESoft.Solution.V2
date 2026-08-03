using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Products.Infrastructure.Auditing;

public sealed class CatalogAuditRecord
{
    private CatalogAuditRecord() { }

    public CatalogAuditRecord(
        Guid id,
        string entityType,
        Guid entityId,
        string action,
        string actorId,
        string payload,
        DateTimeOffset occurredAtUtc)
    {
        Id = id;
        EntityType = entityType;
        EntityId = entityId;
        Action = action;
        ActorId = actorId;
        Payload = payload;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid Id { get; private set; }
    public string EntityType { get; private set; } = null!;
    public Guid EntityId { get; private set; }
    public string Action { get; private set; } = null!;
    public string ActorId { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public DateTimeOffset OccurredAtUtc { get; private set; }
}

public sealed class CatalogAuditRecordConfiguration : IEntityTypeConfiguration<CatalogAuditRecord>
{
    public void Configure(EntityTypeBuilder<CatalogAuditRecord> builder)
    {
        builder.ToTable("CatalogAuditRecords");
        builder.HasKey(record => record.Id);
        builder.Property(record => record.Id).ValueGeneratedNever();
        builder.Property(record => record.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(record => record.Action).HasMaxLength(100).IsRequired();
        builder.Property(record => record.ActorId).HasMaxLength(250).IsRequired();
        builder.Property(record => record.Payload).IsRequired();
        builder.HasIndex(record => new { record.EntityType, record.EntityId, record.OccurredAtUtc });
    }
}
