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
            .Select(line => new OrderLine(line.ProductId, line.Quantity, line.UnitPrice))
            .ToArray();
        var result = await mediator.Send(
            new CreateOrderCommand(request.CustomerId, request.ShipToAddress, lines),
            cancellationToken);
        var response = new CreateOrderResponse(result.OrderId, result.TotalAmount, "Submitted");
        return AcceptedAtAction(nameof(GetOrder), new { orderId = result.OrderId }, response);
    }

    [HttpGet("{orderId:guid}")]
    public ActionResult<OrderProcessingResponse> GetOrder(Guid orderId) =>
        Accepted(new OrderProcessingResponse(
            orderId,
            "Processing",
            "Order processing is asynchronous. Watch service logs for saga progress."));
}
