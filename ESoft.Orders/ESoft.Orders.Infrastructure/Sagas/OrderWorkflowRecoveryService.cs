using ESoft.Contracts.Common.V1;
using ESoft.Contracts.Orders.V1.Events;
using ESoft.Orders.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ESoft.Orders.Infrastructure.Sagas;

public sealed class OrderWorkflowRecoveryService(
    OrdersDbContext db,
    IPublishEndpoint publishEndpoint,
    IOptions<OrderWorkflowOptions> options) : IOrderWorkflowRecoveryService
{
    private readonly OrderWorkflowOptions _options = options.Value;

    public async Task<WorkflowRecoveryResult> RecoverAsync(
        Guid orderId,
        Guid? actorId,
        string actorType,
        string reason,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var state = await db.OrderWorkflows.SingleOrDefaultAsync(
            x => x.CorrelationId == orderId,
            cancellationToken)
            ?? throw new KeyNotFoundException($"Active workflow for order '{orderId}' was not found.");

        if (state.RecoveryAttempts >= _options.MaximumRecoveryAttempts)
            throw new InvalidOperationException(
                $"Workflow '{orderId}' has reached the maximum recovery attempts.");

        var (action, messageId, message) = CreateRecoveryMessage(state);
        state.RecoveryAttempts++;
        state.LastRecoveryAtUtc = DateTimeOffset.UtcNow;
        db.OrderWorkflowRecovery.Add(new OrderWorkflowRecoveryRecord
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            PreviousState = state.CurrentState,
            Action = action,
            Reason = reason.Trim(),
            ActorId = actorId,
            ActorType = actorType,
            MessageId = messageId,
            OccurredAtUtc = state.LastRecoveryAtUtc.Value
        });

        await publishEndpoint.Publish(message, message.GetType(), context =>
        {
            context.MessageId = messageId;
            context.CorrelationId = orderId;
        }, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return new WorkflowRecoveryResult(
            orderId,
            state.CurrentState,
            action,
            state.RecoveryAttempts);
    }

    public async Task<int> ReconcileOverdueAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var overdueIds = await db.OrderWorkflows
            .AsNoTracking()
            .Where(x =>
                x.StepDeadlineUtc <= now &&
                x.RecoveryAttempts < _options.MaximumRecoveryAttempts &&
                (x.CurrentState == "AwaitingInventory" ||
                 x.CurrentState == "AwaitingPayment" ||
                 x.CurrentState == "AwaitingShipping"))
            .OrderBy(x => x.StepDeadlineUtc)
            .Select(x => x.CorrelationId)
            .Take(100)
            .ToArrayAsync(cancellationToken);

        var recovered = 0;
        foreach (var orderId in overdueIds)
        {
            try
            {
                await RecoverAsync(
                    orderId,
                    null,
                    "ReconciliationJob",
                    "Workflow step exceeded its durable deadline.",
                    cancellationToken);
                recovered++;
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
            }
            catch (KeyNotFoundException)
            {
                db.ChangeTracker.Clear();
            }
        }

        return recovered;
    }

    private static (string Action, Guid MessageId, object Message) CreateRecoveryMessage(OrderState state)
    {
        var now = DateTimeOffset.UtcNow;
        return state.CurrentState switch
        {
            "AwaitingInventory" => Create(
                state,
                "TriggerInventoryTimeout",
                "inventory-timeout",
                id => new InventoryReservationTimedOut(id, state.CorrelationId, now, state.CorrelationId)),
            "AwaitingPayment" => Create(
                state,
                "TriggerPaymentTimeout",
                "payment-timeout",
                id => new PaymentChargeTimedOut(id, state.CorrelationId, now, state.CorrelationId)),
            "AwaitingShipping" => Create(
                state,
                "TriggerShippingTimeout",
                "shipping-timeout",
                id => new ShipmentTimedOut(id, state.CorrelationId, now, state.CorrelationId)),
            _ => throw new InvalidOperationException(
                $"Workflow state '{state.CurrentState}' does not support automatic recovery.")
        };
    }

    private static (string Action, Guid MessageId, object Message) Create(
        OrderState state,
        string action,
        string identityStep,
        Func<Guid, object> messageFactory)
    {
        var id = MessageIdentity.Create(state.CorrelationId, identityStep);
        return (action, id, messageFactory(id));
    }
}
