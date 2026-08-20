using System.Security.Cryptography;
using System.Text;
using ESoft.Orders.API.Contracts.V1;
using ESoft.Orders.Application;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Orders.API.Controllers;

/// <summary>
/// Anonymous local-demo handoff from a Cart checkout snapshot. Production checkout
/// continues to use the authenticated Orders endpoint.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/demo-checkout")]
public sealed class DemoCheckoutController(IMediator mediator, IHostEnvironment environment) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateOrderResponse>> Submit(
        DemoCheckoutRequest request,
        [FromHeader(Name = "X-Cart-Session")] string cartSession,
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment()) return NotFound();
        if (string.IsNullOrWhiteSpace(cartSession) || string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest("X-Cart-Session and Idempotency-Key are required for the demo checkout.");
        if (request.Lines.Count == 0) return BadRequest("At least one Cart line is required.");

        var result = await mediator.Send(new CreateOrderCommand(
            CustomerIdFor(cartSession),
            request.ShipToAddress,
            request.Lines.Select(line => new RequestedOrderLine(line.ProductId, line.VariantId, line.Quantity)).ToArray(),
            idempotencyKey.Trim(),
            ActorType: "GuestDemo"), cancellationToken);

        return Accepted(new CreateOrderResponse(result.OrderId, result.TotalAmount, "Submitted"));
    }

    private static Guid CustomerIdFor(string cartSession)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(cartSession));
        return new Guid(hash.AsSpan(0, 16));
    }
}

public sealed class DemoCheckoutRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(500)]
    public string ShipToAddress { get; init; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MinLength(1)]
    public IReadOnlyCollection<DemoCheckoutLine> Lines { get; init; } = [];
}

public sealed class DemoCheckoutLine
{
    public Guid ProductId { get; init; }
    public Guid VariantId { get; init; }
    [System.ComponentModel.DataAnnotations.Range(1, 1000)]
    public int Quantity { get; init; }
}
