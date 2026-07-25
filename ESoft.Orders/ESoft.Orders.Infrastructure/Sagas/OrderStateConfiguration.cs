using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ESoft.Orders.Infrastructure.Sagas;

public sealed class OrderStateConfiguration : IEntityTypeConfiguration<OrderState>
{
    public void Configure(EntityTypeBuilder<OrderState> builder)
    {
        builder.ToTable("OrderWorkflows");
        builder.HasKey(x => x.CorrelationId);
        builder.Property(x => x.CurrentState).HasMaxLength(64);
        builder.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false);
        builder.Property(x => x.ShipToAddress).HasMaxLength(500);
        builder.Property(x => x.FailureReason).HasMaxLength(1000);
        builder.Property(x => x.TotalAmount).HasPrecision(19, 4);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => new { x.CurrentState, x.StepDeadlineUtc });
    }
}
