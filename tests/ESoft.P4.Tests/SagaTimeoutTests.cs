using ESoft.Contracts.Common.V1;
using ESoft.Contracts.Inventory.V1.Commands;
using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Contracts.Orders.V1.Commands;
using ESoft.Contracts.Orders.V1.Events;
using ESoft.Contracts.Payments.V1.Commands;
using ESoft.Contracts.Payments.V1.Events;
using ESoft.Orders.Infrastructure.Sagas;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ESoft.P4.Tests;

public sealed class SagaTimeoutTests
{
    [Fact]
    public async Task InventoryTimeoutCancelsOrder()
    {
        await using var provider = CreateProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        var orderId = await SubmitAsync(harness);
        var saga = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderState>();
        Assert.NotNull(await saga.Exists(orderId, saga.StateMachine.AwaitingInventory));

        await harness.Bus.Publish(new InventoryReservationTimedOut(
            MessageIdentity.Create(orderId, "inventory-timeout"),
            orderId,
            DateTimeOffset.UtcNow,
            orderId));

        Assert.True(await harness.Published.Any<CancelOrder>(x =>
            x.Context.Message.OrderId == orderId &&
            x.Context.Message.Reason.Contains("timed out", StringComparison.OrdinalIgnoreCase)));
        Assert.NotNull(await saga.Exists(orderId, saga.StateMachine.CancellingOrder));
    }

    [Fact]
    public async Task PaymentTimeoutReleasesInventory()
    {
        await using var provider = CreateProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        var orderId = await SubmitAsync(harness);
        await harness.Bus.Publish(new InventoryReserved(Guid.NewGuid(), orderId, DateTimeOffset.UtcNow, orderId));
        var saga = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderState>();
        Assert.NotNull(await saga.Exists(orderId, saga.StateMachine.AwaitingPayment));

        await harness.Bus.Publish(new PaymentChargeTimedOut(
            MessageIdentity.Create(orderId, "payment-timeout"),
            orderId,
            DateTimeOffset.UtcNow,
            orderId));

        Assert.True(await harness.Published.Any<ReleaseInventory>(x =>
            x.Context.Message.OrderId == orderId));
        Assert.NotNull(await saga.Exists(orderId, saga.StateMachine.CompensatingInventory));
    }

    [Fact]
    public async Task ShippingTimeoutRefundsPayment()
    {
        await using var provider = CreateProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        var orderId = await SubmitAsync(harness);
        await harness.Bus.Publish(new InventoryReserved(Guid.NewGuid(), orderId, DateTimeOffset.UtcNow, orderId));
        var paymentId = Guid.NewGuid();
        await harness.Bus.Publish(new PaymentCharged(Guid.NewGuid(), orderId, DateTimeOffset.UtcNow, orderId, paymentId));
        var saga = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderState>();
        Assert.NotNull(await saga.Exists(orderId, saga.StateMachine.AwaitingShipping));

        await harness.Bus.Publish(new ShipmentTimedOut(
            MessageIdentity.Create(orderId, "shipping-timeout"),
            orderId,
            DateTimeOffset.UtcNow,
            orderId));

        Assert.True(await harness.Published.Any<RefundPayment>(x =>
            x.Context.Message.OrderId == orderId &&
            x.Context.Message.PaymentId == paymentId));
        Assert.NotNull(await saga.Exists(orderId, saga.StateMachine.CompensatingPayment));
    }

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Options.Create(new OrderWorkflowOptions
        {
            InventoryTimeout = TimeSpan.FromHours(1),
            PaymentTimeout = TimeSpan.FromHours(1),
            ShippingTimeout = TimeSpan.FromHours(1)
        }));
        services.AddMassTransitTestHarness(config =>
        {
            config.AddDelayedMessageScheduler();
            config.AddSagaStateMachine<OrderStateMachine, OrderState>();
            config.UsingInMemory((context, bus) =>
            {
                bus.UseDelayedMessageScheduler();
                bus.ConfigureEndpoints(context);
            });
        });
        return services.BuildServiceProvider(true);
    }

    private static async Task<Guid> SubmitAsync(ITestHarness harness)
    {
        var orderId = Guid.NewGuid();
        await harness.Bus.Publish(new OrderSubmitted(
            MessageIdentity.Create(orderId, "order-submitted"),
            orderId,
            DateTimeOffset.UtcNow,
            orderId,
            Guid.NewGuid(),
            "Address",
            [new ESoft.Contracts.Common.V1.OrderLine(Guid.NewGuid(), 1, 10m)],
            10m));
        return orderId;
    }
}
