using ESoft.Contracts.Common.V1;
using ESoft.Inventory.Worker.Infrastructure;
using ESoft.Orders.Application;
using ESoft.Orders.Domain;
using ESoft.Orders.Infrastructure.Persistence;
using ESoft.Payments.Service.Infrastructure;
using ESoft.Shippings.Worker.Infrastructure;
using Microsoft.EntityFrameworkCore;
using DomainOrderLine = ESoft.Orders.Domain.OrderLine;

namespace ESoft.P4.Tests;

public sealed class ReliableMessagingTests
{
    [Fact]
    public void MessageIdentityIsStableAndStepSpecific()
    {
        var workflowId = Guid.NewGuid();

        var first = MessageIdentity.Create(workflowId, "charge-payment");
        var retry = MessageIdentity.Create(workflowId, "charge-payment");
        var nextStep = MessageIdentity.Create(workflowId, "ship-order");

        Assert.Equal(first, retry);
        Assert.NotEqual(first, nextStep);
    }

    [Fact]
    public void OrderFingerprintRejectsChangedPayloadButIgnoresEquivalentInstances()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var first = OrderSubmissionFingerprint.Create(
            customerId,
            "Address",
            [new DomainOrderLine(productId, 1, 10m, sku: "SKU-1", displayName: "Product")]);
        var equivalent = OrderSubmissionFingerprint.Create(
            customerId,
            "Address",
            [new DomainOrderLine(productId, 1, 10m, sku: "SKU-1", displayName: "Product")]);
        var changed = OrderSubmissionFingerprint.Create(
            customerId,
            "Address",
            [new DomainOrderLine(productId, 2, 10m, sku: "SKU-1", displayName: "Product")]);

        Assert.Equal(first, equivalent);
        Assert.NotEqual(first, changed);
    }

    [Theory]
    [MemberData(nameof(ReliableDbContexts))]
    public void ReliableServiceModelContainsInboxAndOutbox(Type dbContextType)
    {
        using var db = CreateContext(dbContextType);
        var entityNames = db.Model.GetEntityTypes()
            .Select(x => x.ClrType.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains("InboxState", entityNames);
        Assert.Contains("OutboxMessage", entityNames);
        Assert.Contains("OutboxState", entityNames);
    }

    [Fact]
    public void OrdersModelHasUniqueIdempotencyRecord()
    {
        using var db = new OrdersDbContext(
            new DbContextOptionsBuilder<OrdersDbContext>().UseSqlite("Data Source=:memory:").Options);
        var entity = db.Model.FindEntityType(typeof(OrderSubmissionRecord));

        Assert.NotNull(entity);
        Assert.Contains(entity.GetIndexes(), index =>
            index.IsUnique && index.Properties.Single().Name == nameof(OrderSubmissionRecord.OrderId));
    }

    public static TheoryData<Type> ReliableDbContexts() => new()
    {
        typeof(OrdersDbContext),
        typeof(InventoryDbContext),
        typeof(PaymentsDbContext),
        typeof(ShippingDbContext)
    };

    private static DbContext CreateContext(Type contextType) =>
        contextType == typeof(OrdersDbContext)
            ? new OrdersDbContext(new DbContextOptionsBuilder<OrdersDbContext>().UseSqlite("Data Source=:memory:").Options)
            : contextType == typeof(InventoryDbContext)
                ? new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite("Data Source=:memory:").Options)
                : contextType == typeof(PaymentsDbContext)
                    ? new PaymentsDbContext(new DbContextOptionsBuilder<PaymentsDbContext>().UseSqlite("Data Source=:memory:").Options)
                    : new ShippingDbContext(new DbContextOptionsBuilder<ShippingDbContext>().UseSqlite("Data Source=:memory:").Options);
}
