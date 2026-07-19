using ESoft.Cart.Application;
using ESoft.Cart.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Cart.API.Controllers;

[ApiController]
[Route("api/v1/carts")]
public sealed class CartsController(CartService service) : ControllerBase
{
    [HttpGet("{customerId:guid}")]
    public async Task<ActionResult<ShoppingCart>> Get(Guid customerId, CancellationToken cancellationToken) =>
        Ok(await service.GetAsync(customerId, cancellationToken));

    [HttpPut("{customerId:guid}/items")]
    public async Task<ActionResult<ShoppingCart>> SetItem(Guid customerId, CartItemInput input, CancellationToken cancellationToken) =>
        Ok(await service.SetItemAsync(customerId, input, cancellationToken));

    [HttpDelete("{customerId:guid}/items/{productId:guid}")]
    public async Task<ActionResult<ShoppingCart>> RemoveItem(Guid customerId, Guid productId, CancellationToken cancellationToken) =>
        Ok(await service.RemoveItemAsync(customerId, productId, cancellationToken));
}
