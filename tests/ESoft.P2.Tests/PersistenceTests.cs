using ESoft.Inventory.Worker.Domain;
using ESoft.Inventory.Worker.Infrastructure;
using ESoft.Orders.Domain;
using ESoft.Orders.Infrastructure.Persistence;
using ESoft.Payments.Service.Infrastructure;
using ESoft.Shippings.Worker.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ESoft.P2.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public async Task OrderSnapshotSurvivesANewDbContext()
    {
        await using var connection = await OpenAsync();
        var options = new DbContextOptionsBuilder<OrdersDbContext>().UseSqlite(connection).Options;
        var productId = Guid.NewGuid();
        var order = Order.Submit(Guid.NewGuid(), "Immutable address",
            [new OrderLine(productId, 2, 10m, Guid.NewGuid(), "SKU-1", "Snapshot name", "USD", 1m, 2m)]);
        await using (var write = new OrdersDbContext(options))
        {
            await write.Database.EnsureCreatedAsync();
            await new EfOrderRepository(write).AddAsync(order, default);
            await write.SaveChangesAsync();
        }
        await using var read = new OrdersDbContext(options);
        var restored = await new EfOrderRepository(read).GetAsync(order.Id, default);
        Assert.NotNull(restored);
        Assert.Equal("Snapshot name", restored.Lines.Single().DisplayName);
        Assert.Equal(21m, restored.TotalAmount);
        Assert.Equal("Immutable address", restored.ShipToAddress);
    }

    [Fact]
    public async Task StaleOrderUpdateIsRejectedByOptimisticConcurrency()
    {
        await using var connection = await OpenAsync();
        var options = new DbContextOptionsBuilder<OrdersDbContext>().UseSqlite(connection).Options;
        var order = Order.Submit(Guid.NewGuid(), "Address", [new OrderLine(Guid.NewGuid(), 1, 10m)]);
        await using (var seed = new OrdersDbContext(options))
        {
            await seed.Database.EnsureCreatedAsync();
            await new EfOrderRepository(seed).AddAsync(order, default);
            await seed.SaveChangesAsync();
        }
        await using var first = new OrdersDbContext(options);
        await using var second = new OrdersDbContext(options);
        var firstRepository = new EfOrderRepository(first);
        var secondRepository = new EfOrderRepository(second);
        var firstOrder = (await firstRepository.GetAsync(order.Id, default))!;
        var staleOrder = (await secondRepository.GetAsync(order.Id, default))!;
        firstOrder.Cancel();
        await firstRepository.UpdateAsync(firstOrder, default);
        await first.SaveChangesAsync();
        staleOrder.Cancel();
        await secondRepository.UpdateAsync(staleOrder, default);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public async Task InventoryRejectsOversellAndReleaseRestoresAvailability()
    {
        await using var connection = await OpenAsync();
        var options = new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(connection).Options;
        await using var db = new InventoryDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var stock = await db.StockItems.FirstAsync();
        var repository = new EfInventoryRepository(db);
        await repository.ReserveAsync(Guid.NewGuid(), [new InventoryReservationLine(stock.ProductId, 60, 1m, stock.VariantId, stock.Sku)], default);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.ReserveAsync(Guid.NewGuid(), [new InventoryReservationLine(stock.ProductId, 50, 1m, stock.VariantId, stock.Sku)], default));
        var orderId = Guid.NewGuid();
        await repository.ReserveAsync(orderId, [new InventoryReservationLine(stock.ProductId, 40, 1m, stock.VariantId, stock.Sku)], default);
        await repository.ReleaseAsync(orderId, default);
        Assert.Equal(40, stock.AvailableToSell);
        Assert.Equal(4, stock.AvailabilityVersion);

        db.ChangeTracker.Clear();
        var restored = await db.StockItems.SingleAsync(item => item.Id == stock.Id);
        Assert.Equal(40, restored.AvailableToSell);
        Assert.Equal(4, restored.AvailabilityVersion);
    }

    [Fact]
    public async Task FailedMultiLineInventoryReservationCannotLeakAvailabilityMutation()
    {
        await using var connection = await OpenAsync();
        var options = new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(connection).Options;
        await using var db = new InventoryDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var stocks = await db.StockItems.OrderBy(item => item.Id).Take(2).ToArrayAsync();
        var repository = new EfInventoryRepository(db);

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.ReserveAsync(
            Guid.NewGuid(),
            [
                new InventoryReservationLine(
                    stocks[0].ProductId, 10, 1m, stocks[0].VariantId, stocks[0].Sku),
                new InventoryReservationLine(
                    stocks[1].ProductId, 101, 1m, stocks[1].VariantId, stocks[1].Sku)
            ],
            default));
        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();
        var restored = await db.StockItems.OrderBy(item => item.Id).Take(2).ToArrayAsync();
        Assert.All(restored, stock =>
        {
            Assert.Equal(100, stock.AvailableToSell);
            Assert.Equal(1, stock.AvailabilityVersion);
        });
        Assert.Empty(await db.Reservations.ToListAsync());
        Assert.Empty(await db.Movements.ToListAsync());
    }

    [Fact]
    public async Task PaymentAndRefundSurviveANewDbContext()
    {
        await using var connection = await OpenAsync();
        var options = new DbContextOptionsBuilder<PaymentsDbContext>().UseSqlite(connection).Options;
        Guid paymentId;
        var orderId = Guid.NewGuid();
        await using (var write = new PaymentsDbContext(options))
        {
            await write.Database.EnsureCreatedAsync();
            var repository = new EfPaymentRepository(write);
            var payment = await repository.ChargeAsync(orderId, Guid.NewGuid(), 25m, "USD", default);
            paymentId = payment.Id;
            await repository.RefundAsync(paymentId, orderId, 25m, default);
        }
        await using var read = new PaymentsDbContext(options);
        var restored = await read.Payments.Include(x => x.Refunds).SingleAsync(x => x.Id == paymentId);
        Assert.Equal(ESoft.Payments.Service.Domain.PaymentStatus.Refunded, restored.Status);
        Assert.Single(restored.Refunds);
    }

    [Fact]
    public async Task ShipmentIsUniquePerOrderAndSurvivesANewDbContext()
    {
        await using var connection = await OpenAsync();
        var options = new DbContextOptionsBuilder<ShippingDbContext>().UseSqlite(connection).Options;
        var orderId = Guid.NewGuid();
        Guid shipmentId;
        await using (var write = new ShippingDbContext(options))
        {
            await write.Database.EnsureCreatedAsync();
            var repository = new EfShipmentRepository(write);
            var first = await repository.CreateAsync(orderId, "Address snapshot", default);
            var duplicate = await repository.CreateAsync(orderId, "Changed client address", default);
            Assert.Equal(first.Id, duplicate.Id);
            shipmentId = first.Id;
        }
        await using var read = new ShippingDbContext(options);
        var restored = await read.Shipments.SingleAsync(x => x.Id == shipmentId);
        Assert.Equal("Address snapshot", restored.ShipToAddress);
    }

    private static async Task<SqliteConnection> OpenAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        return connection;
    }
}
