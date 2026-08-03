using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ESoft.Products.Application.Availability;

namespace ESoft.Products.Infrastructure.Availability;

public sealed class VariantAvailabilityProjection
{
    private VariantAvailabilityProjection() { }

    public VariantAvailabilityProjection(
        Guid variantId,
        string normalizedSku,
        string availability,
        long sourceVersion,
        DateTimeOffset occurredAtUtc,
        DateTimeOffset receivedAtUtc)
    {
        VariantId = variantId;
        NormalizedSku = normalizedSku;
        Availability = availability;
        SourceVersion = sourceVersion;
        OccurredAtUtc = occurredAtUtc;
        ReceivedAtUtc = receivedAtUtc;
    }

    public Guid VariantId { get; private set; }
    public string NormalizedSku { get; private set; } = null!;
    public string Availability { get; private set; } = null!;
    public long SourceVersion { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public DateTimeOffset ReceivedAtUtc { get; private set; }

    public void Apply(AvailabilityProjectionUpdate update)
    {
        if (update.VariantId != VariantId)
            throw new InvalidOperationException("Availability update targets a different variant.");
        if (update.SourceVersion <= SourceVersion)
            return;

        NormalizedSku = update.NormalizedSku;
        Availability = update.Availability;
        SourceVersion = update.SourceVersion;
        OccurredAtUtc = update.OccurredAtUtc;
        ReceivedAtUtc = update.ReceivedAtUtc;
    }
}

public sealed class VariantAvailabilityProjectionConfiguration
    : IEntityTypeConfiguration<VariantAvailabilityProjection>
{
    public void Configure(EntityTypeBuilder<VariantAvailabilityProjection> builder)
    {
        builder.ToTable("VariantAvailabilityProjections");
        builder.HasKey(projection => projection.VariantId);
        builder.Property(projection => projection.VariantId).ValueGeneratedNever();
        builder.Property(projection => projection.NormalizedSku).HasMaxLength(100).IsUnicode(false).IsRequired();
        builder.Property(projection => projection.Availability).HasMaxLength(30).IsUnicode(false).IsRequired();
        builder.Property(projection => projection.SourceVersion).IsConcurrencyToken();
        builder.HasIndex(projection => projection.NormalizedSku).IsUnique();
    }
}
