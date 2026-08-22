using ESoft.Contracts.Common.V1;
using ESoft.Contracts.Inventory.V1.Commands;
using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Contracts.Notifications.V1.Commands;
using ESoft.Contracts.Notifications.V1.Events;
using ESoft.Contracts.Orders.V1.Commands;
using ESoft.Contracts.Orders.V1.Events;
using ESoft.Contracts.Payments.V1.Commands;
using ESoft.Contracts.Payments.V1.Events;
using ESoft.Contracts.Shipping.V1.Commands;
using ESoft.Contracts.Shipping.V1.Events;
using ESoft.Orders.Infrastructure.Sagas;
using ESoft.Payments.Service.Application;
using ESoft.Shippings.Worker.Application;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ESoft.P4.Tests;

public sealed class WorkflowDemonstrationTests
{
    [Fact]
    public async Task SuccessfulWorkflowReachesDurableCompletedState()
    {
        await using var provider = CreateProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        var saga = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderState>();
        var orderId = await SubmitAsync(harness);

        await harness.Bus.Publish(new InventoryReserved(
            MessageIdentity.Create(orderId, "inventory-reserved"), orderId, DateTimeOffset.UtcNow, orderId));
        Assert.True(await harness.Published.Any<ChargePayment>(x =>
            x.Context.Message.MessageId == MessageIdentity.Create(orderId, "charge-payment")));

        var paymentId = Guid.NewGuid();
        await harness.Bus.Publish(new PaymentCharged(
            MessageIdentity.Create(orderId, "payment-charged"), orderId, DateTimeOffset.UtcNow, orderId, paymentId));
        Assert.True(await harness.Published.Any<ShipOrder>(x =>
            x.Context.Message.MessageId == MessageIdentity.Create(orderId, "ship-order")));

        var shipmentId = Guid.NewGuid();
        await harness.Bus.Publish(new ShipmentCompleted(
            MessageIdentity.Create(orderId, "shipment-created"), orderId, DateTimeOffset.UtcNow, orderId, shipmentId));
        Assert.True(await harness.Published.Any<SendOrderNotification>(x =>
            x.Context.Message.MessageId == MessageIdentity.Create(orderId, "send-shipped-notification")));

        await harness.Bus.Publish(new NotificationSent(
            MessageIdentity.Create(orderId, "notification-sent"), orderId, DateTimeOffset.UtcNow, orderId));

        var instance = await saga.Exists(orderId, saga.StateMachine.Completed);
        Assert.NotNull(instance);
        Assert.True(await harness.Published.Any<PaymentCharged>(x =>
            x.Context.Message.PaymentId == paymentId));
        Assert.True(await harness.Published.Any<ShipmentCompleted>(x =>
            x.Context.Message.ShipmentId == shipmentId));
    }

    [Fact]
    public async Task ShippingFailureRefundsReleasesAndReachesDurableCompensatedState()
    {
        await using var provider = CreateProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        var saga = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderState>();
        var orderId = await SubmitAsync(harness);
        await harness.Bus.Publish(new InventoryReserved(Guid.NewGuid(), orderId, DateTimeOffset.UtcNow, orderId));
        var paymentId = Guid.NewGuid();
        await harness.Bus.Publish(new PaymentCharged(Guid.NewGuid(), orderId, DateTimeOffset.UtcNow, orderId, paymentId));

        const string failure = "Carrier rejected demo shipment.";
        await harness.Bus.Publish(new ShipmentFailed(
            MessageIdentity.Create(orderId, "shipment-failed"), orderId, DateTimeOffset.UtcNow, orderId, failure));
        Assert.True(await harness.Published.Any<RefundPayment>(x =>
            x.Context.Message.PaymentId == paymentId && x.Context.Message.OrderId == orderId));

        await harness.Bus.Publish(new PaymentRefunded(Guid.NewGuid(), orderId, DateTimeOffset.UtcNow, orderId, paymentId));
        Assert.True(await harness.Published.Any<ReleaseInventory>(x => x.Context.Message.OrderId == orderId));

        await harness.Bus.Publish(new InventoryReleased(Guid.NewGuid(), orderId, DateTimeOffset.UtcNow, orderId));
        Assert.True(await harness.Published.Any<CancelOrder>(x =>
            x.Context.Message.OrderId == orderId && x.Context.Message.Reason == failure));

        await harness.Bus.Publish(new OrderCancelled(Guid.NewGuid(), orderId, DateTimeOffset.UtcNow, orderId));
        var instance = await saga.Exists(orderId, saga.StateMachine.Compensated);
        Assert.NotNull(instance);
    }

    [Fact]
    public async Task PaymentDemoAdapterRejectsOnlyConfiguredAmount()
    {
        var adapter = new DeterministicPaymentAuthorizationAdapter(Options.Create(new PaymentDemoOptions
        {
            Enabled = true,
            RejectAmount = 13.37m,
            RejectionReason = "Configured rejection."
        }));

        await adapter.AuthorizeAsync(10m, "USD", CancellationToken.None);
        var error = await Assert.ThrowsAsync<PaymentRejectedException>(() =>
            adapter.AuthorizeAsync(13.37m, "USD", CancellationToken.None));
        Assert.Equal("Configured rejection.", error.Message);
    }

    [Fact]
    public async Task ShippingDemoAdapterRejectsOnlyConfiguredAddressToken()
    {
        var adapter = new DeterministicShippingCarrierAdapter(Options.Create(new ShippingDemoOptions
        {
            Enabled = true,
            FailureAddressToken = "DEMO-SHIPPING-FAIL",
            FailureReason = "Configured carrier failure."
        }));

        await adapter.CreateShipmentAsync("1 Success Street", CancellationToken.None);
        var error = await Assert.ThrowsAsync<ShippingRejectedException>(() =>
            adapter.CreateShipmentAsync("1 DEMO-SHIPPING-FAIL Street", CancellationToken.None));
        Assert.Equal("Configured carrier failure.", error.Message);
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
            "1 Success Street",
            [new OrderLine(Guid.NewGuid(), 1, 10m)],
            10m));
        Assert.True(await harness.Published.Any<ReserveInventory>(x =>
            x.Context.Message.MessageId == MessageIdentity.Create(orderId, "reserve-inventory")));
        return orderId;
    }
}
