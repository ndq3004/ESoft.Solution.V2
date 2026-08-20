using ESoft.Cart.API.Contracts.V1;
using ESoft.Cart.Application;
using ESoft.Cart.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;
using ESoft.Cart.Infrastructure;

namespace ESoft.Cart.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/carts")]
public sealed class CartsController(
    CartService service,
    IAuthorizationService authorization,
    ICurrentPrincipal currentPrincipal) : ControllerBase
{
    [HttpGet("me")]
    public Task<ActionResult<CartResponse>> GetMine(CancellationToken cancellationToken) =>
        WithCustomerAsync(EsoftPolicies.CartRead, customerId => GetForCustomer(customerId, cancellationToken));

    [HttpGet("{customerId:guid}")]
    public async Task<ActionResult<CartResponse>> Get(Guid customerId, CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(customerId, EsoftPolicies.CartRead)) return Forbid();
        return await GetForCustomer(customerId, cancellationToken);
    }

    [HttpPut("me/items")]
    public Task<ActionResult<CartResponse>> SetMyItem(SetCartItemRequest request, CancellationToken cancellationToken) =>
        WithCustomerAsync(EsoftPolicies.CartModify, customerId => SetForCustomer(customerId, request, cancellationToken));

    [HttpPut("{customerId:guid}/items")]
    public async Task<ActionResult<CartResponse>> SetItem(
        Guid customerId,
        SetCartItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(customerId, EsoftPolicies.CartModify)) return Forbid();
        return await SetForCustomer(customerId, request, cancellationToken);
    }

    [HttpDelete("me/items/{variantId:guid}")]
    public Task<ActionResult<CartResponse>> RemoveMyItem(Guid variantId, CancellationToken cancellationToken) =>
        WithCustomerAsync(EsoftPolicies.CartModify, customerId => RemoveForCustomer(customerId, variantId, cancellationToken));

    [HttpDelete("{customerId:guid}/items/{variantId:guid}")]
    public async Task<ActionResult<CartResponse>> RemoveItem(Guid customerId, Guid variantId, CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(customerId, EsoftPolicies.CartModify)) return Forbid();
        return await RemoveForCustomer(customerId, variantId, cancellationToken);
    }

    [HttpPost("me/checkout-snapshot")]
    public Task<ActionResult<CheckoutSnapshotResponse>> CreateMyCheckoutSnapshot(CancellationToken cancellationToken) =>
        WithCustomerAsync(EsoftPolicies.CartRead, customerId => CreateSnapshotForCustomer(customerId, cancellationToken));

    [HttpPost("{customerId:guid}/checkout-snapshot")]
    public async Task<ActionResult<CheckoutSnapshotResponse>> CreateCheckoutSnapshot(Guid customerId, CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(customerId, EsoftPolicies.CartRead)) return Forbid();
        return await CreateSnapshotForCustomer(customerId, cancellationToken);
    }

    [HttpPost("{customerId:guid}/merge-guest")]
    public async Task<ActionResult<CartResponse>> MergeGuest(Guid customerId, [FromServices] InMemoryGuestCartStore guestStore,
        [FromHeader(Name = "X-Cart-Session")] string sessionKey, CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(customerId, EsoftPolicies.CartModify)) return Forbid();
        if (string.IsNullOrWhiteSpace(sessionKey)) return BadRequest("X-Cart-Session is required.");
        var merged = await service.MergeAsync(customerId, guestStore.Get(sessionKey), cancellationToken);
        guestStore.Remove(sessionKey);
        return Ok(ToResponse(merged));
    }

    [HttpPost("me/merge-guest")]
    public Task<ActionResult<CartResponse>> MergeMyGuest(
        [FromServices] InMemoryGuestCartStore guestStore,
        [FromHeader(Name = "X-Cart-Session")] string sessionKey,
        CancellationToken cancellationToken) =>
        WithCustomerAsync<CartResponse>(EsoftPolicies.CartModify, async customerId =>
        {
            if (string.IsNullOrWhiteSpace(sessionKey)) return BadRequest("X-Cart-Session is required.");
            var merged = await service.MergeAsync(customerId, guestStore.Get(sessionKey), cancellationToken);
            guestStore.Remove(sessionKey);
            return Ok(ToResponse(merged));
        });

    private async Task<bool> IsAuthorizedAsync(Guid customerId, string policy) =>
        (await authorization.AuthorizeAsync(
            User,
            AuthorizationResources.Cart(customerId),
            policy)).Succeeded;

    private async Task<ActionResult<CartResponse>> GetForCustomer(Guid customerId, CancellationToken cancellationToken)
    {
        var result = await service.GetValidatedAsync(customerId, cancellationToken);
        return Ok(ToResponse(result.Cart, result.Changes));
    }

    private async Task<ActionResult<CartResponse>> SetForCustomer(Guid customerId, SetCartItemRequest request, CancellationToken cancellationToken) =>
        Ok(ToResponse(await service.SetItemAsync(customerId,
            new CartItemInput(request.ProductId, request.VariantId, request.Quantity), cancellationToken)));

    private async Task<ActionResult<CartResponse>> RemoveForCustomer(Guid customerId, Guid variantId, CancellationToken cancellationToken) =>
        Ok(ToResponse(await service.RemoveItemAsync(customerId, variantId, cancellationToken)));

    private async Task<ActionResult<CheckoutSnapshotResponse>> CreateSnapshotForCustomer(Guid customerId, CancellationToken cancellationToken) =>
        Ok(ToResponse(await service.CreateCheckoutSnapshotAsync(customerId, cancellationToken)));

    private async Task<ActionResult<T>> WithCustomerAsync<T>(string policy, Func<Guid, Task<ActionResult<T>>> action)
    {
        if (currentPrincipal.CustomerId is not { } customerId) return Forbid();
        if (!await IsAuthorizedAsync(customerId, policy)) return Forbid();
        return await action(customerId);
    }

    internal static CartResponse ToResponse(ShoppingCart cart, IReadOnlyDictionary<Guid, CartLineChange>? changes = null) =>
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
                item.QuotedAtUtc,
                changes?.GetValueOrDefault(item.VariantId)?.PriceChanged ?? false,
                changes?.GetValueOrDefault(item.VariantId)?.ProductStatusChanged ?? false)).ToArray(),
            cart.Subtotal,
            cart.Currency);

    internal static CheckoutSnapshotResponse ToResponse(CartCheckoutSnapshot snapshot) => new(
        snapshot.CustomerId,
        snapshot.Items.Select(item => new CheckoutSnapshotLineResponse(item.ProductId, item.VariantId, item.Sku,
            item.ProductName, item.UnitPrice, item.Currency, item.PriceVersion, item.Quantity,
            item.PriceChanged, item.ProductStatusChanged)).ToArray(),
        snapshot.Subtotal,
        snapshot.Currency,
        snapshot.ValidatedAtUtc);
}
