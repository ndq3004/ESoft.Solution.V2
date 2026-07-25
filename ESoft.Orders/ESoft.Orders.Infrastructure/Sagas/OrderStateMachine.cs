using ESoft.Contracts.Inventory.V1.Commands;
using ESoft.Contracts.Common.V1;
using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Contracts.Notifications.V1.Commands;
using ESoft.Contracts.Notifications.V1.Events;
using ESoft.Contracts.Orders.V1.Commands;
using ESoft.Contracts.Orders.V1.Events;
using ESoft.Contracts.Payments.V1.Commands;
using ESoft.Contracts.Payments.V1.Events;
using ESoft.Contracts.Shipping.V1.Commands;
using ESoft.Contracts.Shipping.V1.Events;
using MassTransit;
using Microsoft.Extensions.Options;

namespace ESoft.Orders.Infrastructure.Sagas;

public sealed class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    private readonly OrderWorkflowOptions _options;

    public OrderStateMachine(IOptions<OrderWorkflowOptions> options)
    {
        _options = options.Value;
        InstanceState(x => x.CurrentState);

        Event(() => OrderSubmitted, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => InventoryReserved, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => InventoryReservationFailed, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => PaymentCharged, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => PaymentFailed, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => ShipmentCompleted, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => ShipmentFailed, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => PaymentRefunded, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => InventoryReleased, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => NotificationSent, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => OrderCancelled, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => InventoryReservationTimedOut, x =>
        {
            x.CorrelateById(context => context.Message.OrderId);
            x.OnMissingInstance(missing => missing.Discard());
        });
        Event(() => PaymentChargeTimedOut, x =>
        {
            x.CorrelateById(context => context.Message.OrderId);
            x.OnMissingInstance(missing => missing.Discard());
        });
        Event(() => ShipmentTimedOut, x =>
        {
            x.CorrelateById(context => context.Message.OrderId);
            x.OnMissingInstance(missing => missing.Discard());
        });

        Initially(
            When(OrderSubmitted)
                .Then(context =>
                {
                    context.Saga.CustomerId = context.Message.CustomerId;
                    context.Saga.ShipToAddress = context.Message.ShipToAddress;
                    context.Saga.TotalAmount = context.Message.TotalAmount;
                    context.Saga.Currency = context.Message.Currency;
                })
                .Publish(context => new ReserveInventory(
                    MessageIdentity.Create(context.Saga.CorrelationId, "reserve-inventory"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Message.Lines))
                .Then(context => StartStep(
                    context.Saga,
                    MessageIdentity.Create(context.Saga.CorrelationId, "reserve-inventory"),
                    _options.InventoryTimeout))
                .ThenAsync(context => context.SchedulePublish(
                    _options.InventoryTimeout,
                    new InventoryReservationTimedOut(
                        MessageIdentity.Create(context.Saga.CorrelationId, "inventory-timeout"),
                        context.Saga.CorrelationId,
                        DateTimeOffset.UtcNow,
                        context.Saga.CorrelationId)))
                .TransitionTo(AwaitingInventory));

        During(AwaitingInventory,
            When(InventoryReserved)
                .Publish(context => new ChargePayment(
                    MessageIdentity.Create(context.Saga.CorrelationId, "charge-payment"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.CustomerId,
                    context.Saga.TotalAmount,
                    context.Saga.Currency))
                .Then(context => StartStep(
                    context.Saga,
                    MessageIdentity.Create(context.Saga.CorrelationId, "charge-payment"),
                    _options.PaymentTimeout))
                .ThenAsync(context => context.SchedulePublish(
                    _options.PaymentTimeout,
                    new PaymentChargeTimedOut(
                        MessageIdentity.Create(context.Saga.CorrelationId, "payment-timeout"),
                        context.Saga.CorrelationId,
                        DateTimeOffset.UtcNow,
                        context.Saga.CorrelationId)))
                .TransitionTo(AwaitingPayment),
            When(InventoryReservationFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .Publish(context => new CancelOrder(
                    MessageIdentity.Create(context.Saga.CorrelationId, "cancel-order-inventory-failed"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Message.Reason))
                .TransitionTo(CancellingOrder),
            When(InventoryReservationTimedOut)
                .Then(context => context.Saga.FailureReason = "Inventory reservation timed out.")
                .Publish(context => new CancelOrder(
                    MessageIdentity.Create(context.Saga.CorrelationId, "cancel-order-inventory-timeout"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.FailureReason!))
                .TransitionTo(CancellingOrder),
            Ignore(PaymentChargeTimedOut),
            Ignore(ShipmentTimedOut));

        During(AwaitingPayment,
            When(PaymentCharged)
                .Then(context => context.Saga.PaymentId = context.Message.PaymentId)
                .Publish(context => new ShipOrder(
                    MessageIdentity.Create(context.Saga.CorrelationId, "ship-order"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.ShipToAddress))
                .Then(context => StartStep(
                    context.Saga,
                    MessageIdentity.Create(context.Saga.CorrelationId, "ship-order"),
                    _options.ShippingTimeout))
                .ThenAsync(context => context.SchedulePublish(
                    _options.ShippingTimeout,
                    new ShipmentTimedOut(
                        MessageIdentity.Create(context.Saga.CorrelationId, "shipping-timeout"),
                        context.Saga.CorrelationId,
                        DateTimeOffset.UtcNow,
                        context.Saga.CorrelationId)))
                .TransitionTo(AwaitingShipping),
            When(PaymentFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .Publish(context => new ReleaseInventory(
                    MessageIdentity.Create(context.Saga.CorrelationId, "release-inventory-payment-failed"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId))
                .TransitionTo(CompensatingInventory),
            When(PaymentChargeTimedOut)
                .Then(context => context.Saga.FailureReason = "Payment charge timed out.")
                .Publish(context => new ReleaseInventory(
                    MessageIdentity.Create(context.Saga.CorrelationId, "release-inventory-payment-timeout"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId))
                .TransitionTo(CompensatingInventory),
            Ignore(InventoryReservationTimedOut),
            Ignore(ShipmentTimedOut));

        During(AwaitingShipping,
            When(ShipmentCompleted)
                .Then(context => context.Saga.ShipmentId = context.Message.ShipmentId)
                .Publish(context => new SendOrderNotification(
                    MessageIdentity.Create(context.Saga.CorrelationId, "send-shipped-notification"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    "Order shipped successfully."))
                .TransitionTo(AwaitingNotification),
            When(ShipmentFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .Publish(context => new RefundPayment(
                    MessageIdentity.Create(context.Saga.CorrelationId, "refund-payment-shipping-failed"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.PaymentId ?? Guid.Empty,
                    context.Saga.TotalAmount))
                .TransitionTo(CompensatingPayment),
            When(ShipmentTimedOut)
                .Then(context => context.Saga.FailureReason = "Shipment creation timed out.")
                .Publish(context => new RefundPayment(
                    MessageIdentity.Create(context.Saga.CorrelationId, "refund-payment-shipping-timeout"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.PaymentId ?? Guid.Empty,
                    context.Saga.TotalAmount))
                .TransitionTo(CompensatingPayment),
            Ignore(InventoryReservationTimedOut),
            Ignore(PaymentChargeTimedOut));

        During(CompensatingPayment,
            When(PaymentRefunded)
                .Publish(context => new ReleaseInventory(
                    MessageIdentity.Create(context.Saga.CorrelationId, "release-inventory-after-refund"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId))
                .TransitionTo(CompensatingInventory),
            Ignore(InventoryReservationTimedOut),
            Ignore(PaymentChargeTimedOut),
            Ignore(ShipmentTimedOut));

        During(CompensatingInventory,
            When(InventoryReleased)
                .Publish(context => new CancelOrder(
                    MessageIdentity.Create(context.Saga.CorrelationId, "cancel-order-compensated"),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.FailureReason ?? "Order workflow failed."))
                .TransitionTo(CancellingOrder),
            Ignore(InventoryReservationTimedOut),
            Ignore(PaymentChargeTimedOut),
            Ignore(ShipmentTimedOut));

        During(CancellingOrder,
            When(OrderCancelled)
                .Finalize(),
            Ignore(InventoryReservationTimedOut),
            Ignore(PaymentChargeTimedOut),
            Ignore(ShipmentTimedOut));

        During(AwaitingNotification,
            When(NotificationSent)
                .Finalize(),
            Ignore(InventoryReservationTimedOut),
            Ignore(PaymentChargeTimedOut),
            Ignore(ShipmentTimedOut));

        SetCompletedWhenFinalized();
    }

    public State AwaitingInventory { get; private set; } = null!;
    public State AwaitingPayment { get; private set; } = null!;
    public State AwaitingShipping { get; private set; } = null!;
    public State AwaitingNotification { get; private set; } = null!;
    public State CompensatingPayment { get; private set; } = null!;
    public State CompensatingInventory { get; private set; } = null!;
    public State CancellingOrder { get; private set; } = null!;

    public Event<OrderSubmitted> OrderSubmitted { get; private set; } = null!;
    public Event<InventoryReserved> InventoryReserved { get; private set; } = null!;
    public Event<InventoryReservationFailed> InventoryReservationFailed { get; private set; } = null!;
    public Event<PaymentCharged> PaymentCharged { get; private set; } = null!;
    public Event<PaymentFailed> PaymentFailed { get; private set; } = null!;
    public Event<ShipmentCompleted> ShipmentCompleted { get; private set; } = null!;
    public Event<ShipmentFailed> ShipmentFailed { get; private set; } = null!;
    public Event<PaymentRefunded> PaymentRefunded { get; private set; } = null!;
    public Event<InventoryReleased> InventoryReleased { get; private set; } = null!;
    public Event<NotificationSent> NotificationSent { get; private set; } = null!;
    public Event<OrderCancelled> OrderCancelled { get; private set; } = null!;
    public Event<InventoryReservationTimedOut> InventoryReservationTimedOut { get; private set; } = null!;
    public Event<PaymentChargeTimedOut> PaymentChargeTimedOut { get; private set; } = null!;
    public Event<ShipmentTimedOut> ShipmentTimedOut { get; private set; } = null!;

    private static void StartStep(OrderState state, Guid commandMessageId, TimeSpan timeout)
    {
        state.StepStartedAtUtc = DateTimeOffset.UtcNow;
        state.StepDeadlineUtc = state.StepStartedAtUtc.Add(timeout);
        state.LastCommandMessageId = commandMessageId;
        state.RecoveryAttempts = 0;
        state.LastRecoveryAtUtc = null;
    }
}
