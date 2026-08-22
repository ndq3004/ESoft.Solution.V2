using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;
using ESoft.Orders.Infrastructure.Sagas;
using ESoft.Orders.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Orders.API.Controllers;

[ApiController]
[Route("api/v1/order-workflows")]
public sealed class OrderWorkflowsController(
    IOrderWorkflowRecoveryService recoveryService,
    ICurrentPrincipal currentPrincipal,
    OrdersDbContext dbContext) : ControllerBase
{
    [Authorize]
    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderWorkflowResponse>> Get(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.Id == orderId, cancellationToken);
        if (order is null) return NotFound();
        if (order.CustomerId != currentPrincipal.InternalPrincipalId &&
            !User.IsInRole(EsoftRoles.Administrator) && !User.IsInRole(EsoftRoles.Fulfillment))
            return Forbid();

        var workflow = await dbContext.OrderWorkflows.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CorrelationId == orderId, cancellationToken);
        var state = workflow?.CurrentState ?? "Submitted";
        var stages = BuildStages(state, workflow?.FailureReason);
        return Ok(new OrderWorkflowResponse(
            order.Id, order.Id, order.Status.ToString(), state, workflow?.PaymentId, workflow?.ShipmentId,
            workflow?.FailureReason, workflow?.LastCommandMessageId, workflow?.StepDeadlineUtc, stages));
    }

    [Authorize(Policy = AuthorizationActions.Orders.Fulfill)]
    [HttpPost("{orderId:guid}/reconcile")]
    public async Task<ActionResult<WorkflowRecoveryResult>> Reconcile(
        Guid orderId,
        ReconcileOrderWorkflowRequest request,
        CancellationToken cancellationToken)
    {
        var result = await recoveryService.RecoverAsync(
            orderId,
            currentPrincipal.InternalPrincipalId,
            User.IsInRole(EsoftRoles.Administrator) ? EsoftRoles.Administrator : EsoftRoles.Fulfillment,
            request.Reason,
            cancellationToken);
        return Accepted(result);
    }

    private static IReadOnlyList<WorkflowStageResponse> BuildStages(string state, string? failureReason)
    {
        var progress = state switch
        {
            "AwaitingInventory" => 1, "AwaitingPayment" => 2, "AwaitingShipping" => 3,
            "AwaitingNotification" => 4, "Completed" => 5, _ when state.StartsWith("Compensating") || state == "CancellingOrder" || state == "Compensated" => -1,
            _ => 0
        };
        string Status(int position) => progress < 0 ? (position == 0 ? "completed" : "compensated") : progress > position ? "completed" : progress == position ? "current" : "pending";
        return
        [
            new("Submitted", Status(0), null),
            new("Inventory reserved", Status(1), progress < 0 ? failureReason : null),
            new("Payment authorized", Status(2), progress < 0 ? failureReason : null),
            new("Shipment created", Status(3), progress < 0 ? failureReason : null),
            new("Completed", Status(4), progress < 0 ? failureReason : null)
        ];
    }
}

public sealed record ReconcileOrderWorkflowRequest(string Reason);
public sealed record OrderWorkflowResponse(Guid OrderId, Guid CorrelationId, string OrderStatus, string SagaState,
    Guid? PaymentId, Guid? ShipmentId, string? FailureReason, Guid? LastCommandMessageId,
    DateTimeOffset? StepDeadlineUtc, IReadOnlyList<WorkflowStageResponse> Stages);
public sealed record WorkflowStageResponse(string Name, string Status, string? Detail);
