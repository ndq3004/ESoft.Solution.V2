using ESoft.Contracts.Orders.V1.Events;
using ESoft.Orders.Infrastructure.Persistence;
using ESoft.Orders.Infrastructure.Sagas;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ESoft.P4.Tests;

public sealed class WorkflowRecoveryTests
{
    [Fact]
    public async Task RecoveryPublishesStableTimeoutAndWritesAuditRecord()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness()
            .BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var dbOptions = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new OrdersDbContext(dbOptions);
        await db.Database.EnsureCreatedAsync();
        var orderId = Guid.NewGuid();
        db.OrderWorkflows.Add(new OrderState
        {
            CorrelationId = orderId,
            CurrentState = "AwaitingPayment",
            CustomerId = Guid.NewGuid(),
            ShipToAddress = "Address",
            TotalAmount = 20m,
            Currency = "USD",
            StepStartedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-10),
            StepDeadlineUtc = DateTimeOffset.UtcNow.AddMinutes(-5),
            LastCommandMessageId = Guid.NewGuid()
        });
        await db.SaveChangesAsync();
        await using var scope = provider.CreateAsyncScope();
        var service = new OrderWorkflowRecoveryService(
            db,
            scope.ServiceProvider.GetRequiredService<IPublishEndpoint>(),
            Options.Create(new OrderWorkflowOptions { MaximumRecoveryAttempts = 1 }));

        var result = await service.RecoverAsync(
            orderId,
            Guid.NewGuid(),
            "Administrator",
            "Payment provider timeout confirmed.",
            default);

        Assert.Equal("TriggerPaymentTimeout", result.RecoveryAction);
        Assert.True(await harness.Published.Any<PaymentChargeTimedOut>());
        var audit = await db.OrderWorkflowRecovery.SingleAsync();
        Assert.Equal(orderId, audit.OrderId);
        Assert.Equal(1, result.Attempt);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RecoverAsync(orderId, null, "Administrator", "Retry again.", default));
    }
}
