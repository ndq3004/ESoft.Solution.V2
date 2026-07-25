using ESoft.Orders.Application;
using ESoft.Orders.API.Contracts.V1;
using ESoft.Orders.Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;

namespace ESoft.Orders.API.Controllers;

[ApiController]
[Route("api/v1/orders")]
public sealed class OrdersController(
    IMediator mediator,
    ICurrentPrincipal currentPrincipal,
    IAuthorizationService authorization) : ControllerBase
{
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<CreateOrderResponse>> CreateOrder(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var idempotencyValues) ||
            string.IsNullOrWhiteSpace(idempotencyValues.ToString()))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Idempotency-Key is required.",
                Detail = "Supply a stable Idempotency-Key header when submitting an order.",
                Status = StatusCodes.Status400BadRequest
            });
        }
        var idempotencyKey = idempotencyValues.ToString().Trim();
        if (idempotencyKey.Length > 128)
            return BadRequest(new ProblemDetails { Title = "Idempotency-Key cannot exceed 128 characters." });
        if (currentPrincipal.CustomerId is not { } customerId) return Forbid();
        var authorizationResult = await authorization.AuthorizeAsync(
            User,
            AuthorizationResources.Customer(customerId),
            EsoftPolicies.OrdersCreate);
        if (!authorizationResult.Succeeded) return Forbid();
        var lines = request.Lines
            .Select(line => new OrderLine(
                line.ProductId, line.Quantity, line.UnitPrice, line.VariantId,
                line.Sku, line.DisplayName, line.Currency, line.Discount, line.Tax))
            .ToArray();
        var result = await mediator.Send(
            new CreateOrderCommand(
                customerId,
                request.ShipToAddress,
                lines,
                idempotencyKey,
                currentPrincipal.InternalPrincipalId,
                EsoftRoles.Customer),
            cancellationToken);
        var response = new CreateOrderResponse(result.OrderId, result.TotalAmount, "Submitted");
        return AcceptedAtAction(nameof(GetOrder), new { orderId = result.OrderId }, response);
    }

    [Authorize]
    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderProcessingResponse>> GetOrder(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await mediator.Send(new GetOrderQuery(orderId), cancellationToken);
        if (order is null) return NotFound();
        var authorizationResult = await authorization.AuthorizeAsync(
            User,
            AuthorizationResources.Order(order.Id, order.CustomerId, order.Status.ToString()),
            EsoftPolicies.OrdersRead);
        if (!authorizationResult.Succeeded) return Forbid();
        var lines = order.Lines.Select(line => new OrderLineSnapshotResponse(
            line.ProductId, line.VariantId, line.Sku, line.DisplayName, line.Quantity,
            line.UnitPrice, line.Discount, line.Tax, line.LineTotal, line.Currency)).ToArray();
        return Ok(new OrderProcessingResponse(
            order.Id, order.Status.ToString(), "Order snapshot loaded from Orders storage.",
            order.CustomerId, order.ShipToAddress, lines, order.Subtotal, order.DiscountTotal,
            order.TaxTotal, order.TotalAmount, order.Currency, order.SubmittedAtUtc));
    }
}
