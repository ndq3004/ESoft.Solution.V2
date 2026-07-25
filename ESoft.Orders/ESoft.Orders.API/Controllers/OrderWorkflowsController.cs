using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;
using ESoft.Orders.Infrastructure.Sagas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Orders.API.Controllers;

[ApiController]
[Route("api/v1/order-workflows")]
public sealed class OrderWorkflowsController(
    IOrderWorkflowRecoveryService recoveryService,
    ICurrentPrincipal currentPrincipal) : ControllerBase
{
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
}

public sealed record ReconcileOrderWorkflowRequest(string Reason);
