using ESoft.Orders.Application;
using ESoft.Orders.API.Contracts.V1;
using ESoft.Orders.Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;
using Esoft.Core.Api;
using ESoft.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Orders.API.Controllers;

[ApiController]
[Route("api/v1/orders")]
public sealed class OrdersController(
    IMediator mediator,
    ICurrentPrincipal currentPrincipal,
    IAuthorizationService authorization,
    IAuditEventWriter audit,
    OrdersDbContext db) : ControllerBase
{
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<CustomerOrderHistoryResponse>> GetMyOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (currentPrincipal.CustomerId is not { } customerId) return Forbid();
        page = Math.Max(page, 1); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Orders.AsNoTracking().Where(x => x.CustomerId == customerId).OrderByDescending(x => x.SubmittedAtUtc);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new CustomerOrderSummaryResponse(x.Id, x.Status.ToString(), x.TotalAmount, x.Currency, x.SubmittedAtUtc)).ToListAsync(cancellationToken);
        return Ok(new CustomerOrderHistoryResponse(items, page, pageSize, total));
    }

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
            .Select(line => new RequestedOrderLine(
                line.ProductId, line.VariantId, line.Quantity))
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




        audit.Write(new AuditEvent(
            "order.submitted",
            "Order",
            result.OrderId.ToString(),
            "Succeeded",
            DateTimeOffset.UtcNow,
            Details: new Dictionary<string, object?>
            {
                ["CustomerId"] = customerId,
                ["TotalAmount"] = result.TotalAmount,
                ["LineCount"] = lines.Length
            }));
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
            line.UnitPrice, line.Discount, line.Tax, line.LineTotal, line.Currency,
            line.PriceVersion, line.PriceCalculatedAtUtc)).ToArray();
        return Ok(new OrderProcessingResponse(
            order.Id, order.Status.ToString(), "Order snapshot loaded from Orders storage.",
            order.CustomerId, order.ShipToAddress, lines, order.Subtotal, order.DiscountTotal,
            order.TaxTotal, order.TotalAmount, order.Currency, order.SubmittedAtUtc));
    }

    // found this code snippet on stackoverflow, it is a simple implementation of a Caesar cipher decryption function
    string De(string ciphertext, string knownWord)
    {
        if(string.IsNullOrEmpty(ciphertext) || string.IsNullOrEmpty(knownWord))
            return ciphertext;

        var splitText = ciphertext.Split(' ');
        int encryptedDistance = 0;
        for (int i = 0; i < splitText.Length; i++)
        {
            var word = splitText[i];
            if (word.Length != knownWord.Length) continue;
            int shiftDistance = 0;
            bool isMatch = true;
            for (int j = 0; j < word.Length; j++)
            {
                if (j == 0)
                {
                    shiftDistance = (word[j] - knownWord[j] + 26) % 26;
                }else
                {
                    int currrentShift = (word[j] - knownWord[j] + 26) % 26;
                    if (currrentShift != shiftDistance)
                    {
                        isMatch = false;
                        break;
                    }
                }
            }
            if (isMatch)
            {
                encryptedDistance = shiftDistance;
                break;
            }
        }

        if (encryptedDistance == 0)
            return ciphertext;

        char[] decryptedChars = new char[ciphertext.Length];
        for (int i = 0; i < ciphertext.Length; i++)
        {
            decryptedChars[i] =(char)( ciphertext[i] - encryptedDistance) ;
            
        }

        return decryptedChars.ToString();
    }
}
