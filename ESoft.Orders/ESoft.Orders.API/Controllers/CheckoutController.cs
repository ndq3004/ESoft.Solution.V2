using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;
using ESoft.Orders.API.Contracts.V1;
using ESoft.Orders.Application;
using ESoft.Orders.Domain;
using ESoft.Orders.API.Checkout;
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
    IAuthorizationService authorization,
    ICustomerAddressResolver addresses) : ControllerBase
{
    [HttpPost("preview")]
    public async Task<ActionResult<CheckoutPreviewResponse>> Preview(CheckoutRequest request, CancellationToken cancellationToken)
    {
        if (!await CanCreateAsync()) return Forbid();
        var details = await DetailsAsync(request, cancellationToken); if (details is null) return BadRequest(new ProblemDetails { Title = "A valid saved or entered address is required." });
        return Ok(ToResponse(await checkoutService.PreviewAsync(currentPrincipal.CustomerId!.Value, details, request.PromotionCodes, cancellationToken)));
    }

    [HttpPost("submit")]
    public async Task<ActionResult<CreateOrderResponse>> Submit(CheckoutRequest request, CancellationToken cancellationToken)
    {
        if (!await CanCreateAsync()) return Forbid();
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var values) || string.IsNullOrWhiteSpace(values.ToString()))
            return BadRequest(new ProblemDetails { Title = "Idempotency-Key is required.", Status = StatusCodes.Status400BadRequest });

        var details = await DetailsAsync(request, cancellationToken); if (details is null) return BadRequest(new ProblemDetails { Title = "A valid saved or entered address is required." });
        var preview = await checkoutService.PreviewAsync(currentPrincipal.CustomerId!.Value, details, request.PromotionCodes, cancellationToken);
        var result = await mediator.Send(new CreateOrderCommand(
            currentPrincipal.CustomerId!.Value,
            details.ShippingAddress,
            preview.Lines.Select(line => new RequestedOrderLine(line.ProductId, line.VariantId, line.Quantity)).ToArray(),
            values.ToString().Trim(),
            currentPrincipal.InternalPrincipalId,
            EsoftRoles.Customer,
            new OrderCheckoutSnapshot(request.ContactEmail, request.ContactName, details.BillingAddress,
                request.ShippingMethod, request.PaymentMethod, preview.ShippingTotal, preview.CalculatedAtUtc), request.PromotionCodes), cancellationToken);
        return Accepted(new CreateOrderResponse(result.OrderId, result.TotalAmount, "Submitted"));
    }

    private async Task<bool> CanCreateAsync() => currentPrincipal.CustomerId is { } customerId &&
        (await authorization.AuthorizeAsync(User, AuthorizationResources.Customer(customerId), EsoftPolicies.OrdersCreate)).Succeeded;

    private async Task<CheckoutDetails?> DetailsAsync(CheckoutRequest request, CancellationToken ct)
    {
        var shipping = request.SavedShippingAddressId is { } shipId ? await addresses.ResolveAsync(shipId, true, ct) : request.ShippingAddress;
        var billing = request.SavedBillingAddressId is { } billId ? await addresses.ResolveAsync(billId, false, ct) : request.BillingAddress ?? shipping;
        return string.IsNullOrWhiteSpace(shipping) || string.IsNullOrWhiteSpace(billing) ? null : new CheckoutDetails(request.ContactEmail, request.ContactName, shipping, billing, request.ShippingMethod, request.PaymentMethod);
    }
    private static CheckoutPreviewResponse ToResponse(CheckoutPreview preview) => new(preview.Lines.Select(line =>
        new CheckoutPreviewLineResponse(line.ProductId, line.VariantId, line.Sku, line.DisplayName, line.Quantity,
            line.UnitPrice, line.Discount, line.LineTotal, line.Currency, line.PriceVersion)).ToArray(), preview.Subtotal,
        preview.DiscountTotal, preview.TaxTotal, preview.ShippingTotal, preview.Total, preview.Currency, preview.CalculatedAtUtc,
        preview.PromotionRejections?.Select(x => new PromotionRejectionResponse(x.Code, x.Reason)).ToArray(),
        preview.AppliedPromotions?.Select(x => new AppliedPromotionResponse(x.PromotionId, x.Code, x.PromotionVersion, x.Discount, x.FreeShipping)).ToArray());
}
