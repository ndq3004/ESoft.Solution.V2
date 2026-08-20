using ESoft.Cart.API.Contracts.V1;
using ESoft.Cart.Application;
using ESoft.Cart.Domain;
using ESoft.Cart.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Cart.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/guest-carts")]
public sealed class GuestCartsController(InMemoryGuestCartStore store, CartService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CartResponse>> Get(CancellationToken cancellationToken)
    {
        var result = await service.RevalidateAsync(store.Get(SessionKey()), cancellationToken);
        return Ok(CartsController.ToResponse(result.Cart, result.Changes));
    }
    [HttpPut("items")]
    public async Task<ActionResult<CartResponse>> SetItem(SetCartItemRequest request, CancellationToken cancellationToken)
    {
        var cart = store.Get(SessionKey());
        await service.SetItemAsync(cart, new CartItemInput(request.ProductId, request.VariantId, request.Quantity), cancellationToken);
        return Ok(ToResponse(cart));
    }
    [HttpDelete("items/{variantId:guid}")]
    public ActionResult<CartResponse> RemoveItem(Guid variantId) { var cart = store.Get(SessionKey()); cart.RemoveItem(variantId); return Ok(ToResponse(cart)); }

    [HttpDelete("items")]
    public NoContentResult Clear()
    {
        store.Remove(SessionKey());
        return NoContent();
    }

    [HttpPost("checkout-snapshot")]
    public async Task<ActionResult<CheckoutSnapshotResponse>> CreateCheckoutSnapshot(CancellationToken cancellationToken)
    {
        var result = await service.RevalidateAsync(store.Get(SessionKey()), cancellationToken);
        return Ok(CartsController.ToResponse(CartCheckoutSnapshot.From(result.Cart, result.Changes)));
    }
    private string SessionKey() => Request.Headers.TryGetValue("X-Cart-Session", out var value) && value.ToString().Length is > 0 and <= 128 ? value.ToString() : HttpContext.TraceIdentifier;
    private static CartResponse ToResponse(ShoppingCart cart) => new(cart.CustomerId, cart.Items.Select(item => new CartItemResponse(item.ProductId, item.ProductName, item.UnitPrice, item.Quantity, item.UnitPrice * item.Quantity, item.VariantId, item.Sku, item.Currency, item.PriceVersion, item.QuotedAtUtc)).ToArray(), cart.Subtotal, cart.Currency);
}
