using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Orders.Infrastructure.Sagas;

public sealed class OrderWorkflowRecoveryRecordConfiguration
    : IEntityTypeConfiguration<OrderWorkflowRecoveryRecord>
{
    public void Configure(EntityTypeBuilder<OrderWorkflowRecoveryRecord> builder)
    {
        builder.ToTable("OrderWorkflowRecovery");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PreviousState).HasMaxLength(64);
        builder.Property(x => x.Action).HasMaxLength(100);
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.ActorType).HasMaxLength(50);
        builder.HasIndex(x => new { x.OrderId, x.OccurredAtUtc });
        builder.HasIndex(x => x.MessageId);
    }
}
