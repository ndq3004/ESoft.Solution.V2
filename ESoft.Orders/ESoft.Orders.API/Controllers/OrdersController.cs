using ESoft.Contracts;
using ESoft.Orders.Application;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Orders.API.Controllers;

[ApiController]
[Route("api/v1/orders")]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateOrderResult>> CreateOrder(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new CreateOrderCommand(request.CustomerId, request.ShipToAddress, request.Lines), cancellationToken);
        return AcceptedAtAction(nameof(GetOrder), new { orderId = result.OrderId }, result);
    }

    [HttpGet("{orderId:guid}")]
    public IActionResult GetOrder(Guid orderId)
    {
        return Accepted(new { OrderId = orderId, Message = "Order processing is asynchronous. Watch service logs for saga progress." });
    }
}

public sealed record CreateOrderRequest(Guid CustomerId, string ShipToAddress, IReadOnlyCollection<OrderLine> Lines);
