using ESoft.Cart.API.Contracts.V1;
using ESoft.Cart.Application;
using ESoft.Cart.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Cart.API.Controllers;

[ApiController]
[Route("api/v1/carts")]
public sealed class CartsController(CartService service) : ControllerBase
{
    [HttpGet("{customerId:guid}")]
    public async Task<ActionResult<CartResponse>> Get(Guid customerId, CancellationToken cancellationToken) =>
        Ok(ToResponse(await service.GetAsync(customerId, cancellationToken)));

    [HttpPut("{customerId:guid}/items")]
    public async Task<ActionResult<CartResponse>> SetItem(
        Guid customerId,
        SetCartItemRequest request,
        CancellationToken cancellationToken) =>
        Ok(ToResponse(await service.SetItemAsync(
            customerId,
            new CartItemInput(request.ProductId, request.ProductName, request.UnitPrice, request.Quantity),
            cancellationToken)));

    [HttpDelete("{customerId:guid}/items/{productId:guid}")]
    public async Task<ActionResult<CartResponse>> RemoveItem(Guid customerId, Guid productId, CancellationToken cancellationToken) =>
        Ok(ToResponse(await service.RemoveItemAsync(customerId, productId, cancellationToken)));

    private static CartResponse ToResponse(ShoppingCart cart) =>
        new(
            cart.CustomerId,
            cart.Items.Select(item => new CartItemResponse(
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity,
                item.UnitPrice * item.Quantity)).ToArray(),
            cart.Subtotal);
}
