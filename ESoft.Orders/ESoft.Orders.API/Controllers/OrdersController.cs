using ESoft.Orders.Application;
using ESoft.Orders.API.Contracts.V1;
using ESoft.Orders.Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Orders.API.Controllers;

[ApiController]
[Route("api/v1/orders")]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateOrderResponse>> CreateOrder(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var lines = request.Lines
            .Select(line => new OrderLine(
                line.ProductId, line.Quantity, line.UnitPrice, line.VariantId,
                line.Sku, line.DisplayName, line.Currency, line.Discount, line.Tax))
            .ToArray();
        var result = await mediator.Send(
            new CreateOrderCommand(request.CustomerId, request.ShipToAddress, lines),
            cancellationToken);
        var response = new CreateOrderResponse(result.OrderId, result.TotalAmount, "Submitted");
        return AcceptedAtAction(nameof(GetOrder), new { orderId = result.OrderId }, response);
    }

    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderProcessingResponse>> GetOrder(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await mediator.Send(new GetOrderQuery(orderId), cancellationToken);
        if (order is null) return NotFound();
        var lines = order.Lines.Select(line => new OrderLineSnapshotResponse(
            line.ProductId, line.VariantId, line.Sku, line.DisplayName, line.Quantity,
            line.UnitPrice, line.Discount, line.Tax, line.LineTotal, line.Currency)).ToArray();
        return Ok(new OrderProcessingResponse(
            order.Id, order.Status.ToString(), "Order snapshot loaded from Orders storage.",
            order.CustomerId, order.ShipToAddress, lines, order.Subtotal, order.DiscountTotal,
            order.TaxTotal, order.TotalAmount, order.Currency, order.SubmittedAtUtc));
    }
}
