using ESoft.Orders.Domain;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using ESoft.Orders.Infrastructure.Sagas;

namespace ESoft.Orders.Infrastructure.Persistence;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();
    public DbSet<OrderSubmissionRecord> OrderSubmissions => Set<OrderSubmissionRecord>();
    public DbSet<OrderState> OrderWorkflows => Set<OrderState>();
    public DbSet<OrderWorkflowRecoveryRecord> OrderWorkflowRecovery => Set<OrderWorkflowRecoveryRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrdersDbContext).Assembly);
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
