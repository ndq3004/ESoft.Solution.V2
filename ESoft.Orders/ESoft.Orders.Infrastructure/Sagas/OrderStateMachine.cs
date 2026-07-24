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
using MassTransit;

namespace ESoft.Orders.Infrastructure.Sagas;

public sealed class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    public OrderStateMachine()
    {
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
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Message.Lines))
                .TransitionTo(AwaitingInventory));

        During(AwaitingInventory,
            When(InventoryReserved)
                .Publish(context => new ChargePayment(
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.CustomerId,
                    context.Saga.TotalAmount,
                    context.Saga.Currency))
                .TransitionTo(AwaitingPayment),
            When(InventoryReservationFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .Publish(context => new CancelOrder(
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Message.Reason))
                .TransitionTo(CancellingOrder));

        During(AwaitingPayment,
            When(PaymentCharged)
                .Then(context => context.Saga.PaymentId = context.Message.PaymentId)
                .Publish(context => new ShipOrder(
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.ShipToAddress))
                .TransitionTo(AwaitingShipping),
            When(PaymentFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .Publish(context => new ReleaseInventory(
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId))
                .TransitionTo(CompensatingInventory));

        During(AwaitingShipping,
            When(ShipmentCompleted)
                .Then(context => context.Saga.ShipmentId = context.Message.ShipmentId)
                .Publish(context => new SendOrderNotification(
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    "Order shipped successfully."))
                .TransitionTo(AwaitingNotification),
            When(ShipmentFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .Publish(context => new RefundPayment(
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.PaymentId ?? Guid.Empty,
                    context.Saga.TotalAmount))
                .TransitionTo(CompensatingPayment));

        During(CompensatingPayment,
            When(PaymentRefunded)
                .Publish(context => new ReleaseInventory(
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId))
                .TransitionTo(CompensatingInventory));

        During(CompensatingInventory,
            When(InventoryReleased)
                .Publish(context => new CancelOrder(
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    DateTimeOffset.UtcNow,
                    context.Saga.CorrelationId,
                    context.Saga.FailureReason ?? "Order workflow failed."))
                .TransitionTo(CancellingOrder));

        During(CancellingOrder,
            When(OrderCancelled)
                .Finalize());

        During(AwaitingNotification,
            When(NotificationSent)
                .Finalize());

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
}
