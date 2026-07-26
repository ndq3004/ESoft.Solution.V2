using ESoft.Cart.API.Contracts.V1;
using ESoft.Cart.Application;
using ESoft.Cart.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;

namespace ESoft.Cart.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/carts")]
public sealed class CartsController(
    CartService service,
    IAuthorizationService authorization) : ControllerBase
{
    [HttpGet("{customerId:guid}")]
    public async Task<ActionResult<CartResponse>> Get(Guid customerId, CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(customerId, EsoftPolicies.CartRead)) return Forbid();
        return Ok(ToResponse(await service.GetAsync(customerId, cancellationToken)));
    }

    [HttpPut("{customerId:guid}/items")]
    public async Task<ActionResult<CartResponse>> SetItem(
        Guid customerId,
        SetCartItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(customerId, EsoftPolicies.CartModify)) return Forbid();
        return Ok(ToResponse(await service.SetItemAsync(
            customerId,
            new CartItemInput(request.ProductId, request.VariantId, request.Quantity),
            cancellationToken)));
    }

    [HttpDelete("{customerId:guid}/items/{productId:guid}")]
    public async Task<ActionResult<CartResponse>> RemoveItem(Guid customerId, Guid productId, CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(customerId, EsoftPolicies.CartModify)) return Forbid();
        return Ok(ToResponse(await service.RemoveItemAsync(customerId, productId, cancellationToken)));
    }

    private async Task<bool> IsAuthorizedAsync(Guid customerId, string policy) =>
        (await authorization.AuthorizeAsync(
            User,
            AuthorizationResources.Cart(customerId),
            policy)).Succeeded;

    private static CartResponse ToResponse(ShoppingCart cart) =>
        new(
            cart.CustomerId,
            cart.Items.Select(item => new CartItemResponse(
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity,
                item.UnitPrice * item.Quantity,
                item.VariantId,
                item.Sku,
                item.Currency,
                item.PriceVersion,
                item.QuotedAtUtc)).ToArray(),
            cart.Subtotal,
            cart.Currency);
}
