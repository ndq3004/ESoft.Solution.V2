using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;
using ESoft.Orders.API.Contracts.V1;
using ESoft.Orders.Application;
using ESoft.Orders.Domain;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Orders.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/checkout")]
public sealed class CheckoutController(
    CheckoutService checkoutService,
    IMediator mediator,
    ICurrentPrincipal currentPrincipal,
    IAuthorizationService authorization) : ControllerBase
{
    [HttpPost("preview")]
    public async Task<ActionResult<CheckoutPreviewResponse>> Preview(CheckoutRequest request, CancellationToken cancellationToken)
    {
        if (!await CanCreateAsync()) return Forbid();
        return Ok(ToResponse(await checkoutService.PreviewAsync(currentPrincipal.CustomerId!.Value, ToDetails(request), cancellationToken)));
    }

    [HttpPost("submit")]
    public async Task<ActionResult<CreateOrderResponse>> Submit(CheckoutRequest request, CancellationToken cancellationToken)
    {
        if (!await CanCreateAsync()) return Forbid();
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var values) || string.IsNullOrWhiteSpace(values.ToString()))
            return BadRequest(new ProblemDetails { Title = "Idempotency-Key is required.", Status = StatusCodes.Status400BadRequest });

        var preview = await checkoutService.PreviewAsync(currentPrincipal.CustomerId!.Value, ToDetails(request), cancellationToken);
        var result = await mediator.Send(new CreateOrderCommand(
            currentPrincipal.CustomerId!.Value,
            request.ShippingAddress,
            preview.Lines.Select(line => new RequestedOrderLine(line.ProductId, line.VariantId, line.Quantity)).ToArray(),
            values.ToString().Trim(),
            currentPrincipal.InternalPrincipalId,
            EsoftRoles.Customer,
            new OrderCheckoutSnapshot(request.ContactEmail, request.ContactName, request.BillingAddress,
                request.ShippingMethod, request.PaymentMethod, preview.ShippingTotal, preview.CalculatedAtUtc)), cancellationToken);
        return Accepted(new CreateOrderResponse(result.OrderId, result.TotalAmount, "Submitted"));
    }

    private async Task<bool> CanCreateAsync() => currentPrincipal.CustomerId is { } customerId &&
        (await authorization.AuthorizeAsync(User, AuthorizationResources.Customer(customerId), EsoftPolicies.OrdersCreate)).Succeeded;

    private static CheckoutDetails ToDetails(CheckoutRequest request) => new(request.ContactEmail, request.ContactName,
        request.ShippingAddress, request.BillingAddress, request.ShippingMethod, request.PaymentMethod);
    private static CheckoutPreviewResponse ToResponse(CheckoutPreview preview) => new(preview.Lines.Select(line =>
        new CheckoutPreviewLineResponse(line.ProductId, line.VariantId, line.Sku, line.DisplayName, line.Quantity,
            line.UnitPrice, line.LineTotal, line.Currency, line.PriceVersion)).ToArray(), preview.Subtotal,
        preview.DiscountTotal, preview.TaxTotal, preview.ShippingTotal, preview.Total, preview.Currency, preview.CalculatedAtUtc);
}
