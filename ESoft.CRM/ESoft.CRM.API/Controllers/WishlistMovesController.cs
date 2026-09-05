using ESoft.CRM.API.Contracts.V1;
using ESoft.CRM.Application.Wishlists;
using ESoft.CRM.Domain.Entities;
using ESoft.CRM.Infrastructure.Persistence;
using Esoft.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ESoft.CRM.API.Controllers;

[ApiController, Authorize, Route("api/v1/customers/me/wishlists")]
public sealed class WishlistMovesController(WriteDbContext db, ICurrentPrincipal principal,
    IWishlistCatalogClient catalog, IWishlistCartClient cart) : ControllerBase
{
    [HttpPost("{wishlistId:guid}/items/{itemId:guid}/move-to-cart")]
    public async Task<ActionResult<MoveWishlistItemToCartResponse>> Move(Guid wishlistId, Guid itemId, CancellationToken ct)
    {
        if (principal.CustomerId is not { } customerId) return Forbid();
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var values))
            return BadRequest(new ProblemDetails { Title = "Idempotency-Key is required.", Status = 400 });
        string key;
        try { key = WishlistMoveReceipt.NormalizeKey(values.ToString()); }
        catch (ArgumentException ex) { return BadRequest(new ProblemDetails { Title = ex.Message, Status = 400 }); }

        var prior = await db.WishlistMoveReceipts.AsNoTracking().SingleOrDefaultAsync(x => x.CustomerId == customerId && x.IdempotencyKey == key, ct);
        if (prior is not null) return prior.Matches(wishlistId, itemId) ? Ok(ToResponse(prior)) : ConflictProblem("Idempotency-Key was used for another wishlist item.");

        var wishlist = await db.Wishlists.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == wishlistId && x.CustomerId == customerId, ct);
        var item = wishlist?.Items.SingleOrDefault(x => x.Id == itemId);
        if (item is null) return NotFound();

        IReadOnlyDictionary<Guid, WishlistVariantSnapshot> snapshots;
        try { snapshots = await catalog.GetVariantSnapshotsAsync([item.VariantId], ct); }
        catch (WishlistCatalogUnavailableException) { return DependencyProblem("Products is unavailable; the wishlist item was not removed."); }
        if (!snapshots.TryGetValue(item.VariantId, out var snapshot) || snapshot.ProductId != item.ProductId)
            return ConflictProblem("The saved variant is no longer available in the catalog.");
        if (!snapshot.IsSellable)
            return ConflictProblem($"The saved variant is not currently sellable ({snapshot.Availability}).");

        WishlistCartResult cartResult;
        try { cartResult = await cart.SetItemAsync(customerId, item.ProductId, item.VariantId, item.DesiredQuantity, key, ct); }
        catch (WishlistCartUnavailableException) { return DependencyProblem("Cart is unavailable; the wishlist item was not removed."); }

        var receipt = WishlistMoveReceipt.Create(customerId, key, wishlistId, itemId, cartResult.ProductId,
            cartResult.VariantId, cartResult.Quantity, cartResult.ProductName, cartResult.Sku, cartResult.UnitPrice,
            cartResult.Currency, cartResult.PriceVersion, cartResult.QuotedAtUtc, cartResult.CartSubtotal);
        wishlist!.RemoveItem(itemId);
        db.WishlistMoveReceipts.Add(receipt);
        try { await db.SaveChangesAsync(ct); return Ok(ToResponse(receipt)); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var raced = await db.WishlistMoveReceipts.AsNoTracking().SingleOrDefaultAsync(x => x.CustomerId == customerId && x.IdempotencyKey == key, ct);
            return raced is not null && raced.Matches(wishlistId, itemId) ? Ok(ToResponse(raced)) : ConflictProblem("The wishlist item changed concurrently.");
        }
    }

    private ObjectResult ConflictProblem(string detail) => Conflict(new ProblemDetails { Title = "Wishlist conflict", Detail = detail, Status = 409 });
    private ObjectResult DependencyProblem(string detail) => StatusCode(503, new ProblemDetails { Title = "Wishlist dependency unavailable", Detail = detail, Status = 503 });
    private static MoveWishlistItemToCartResponse ToResponse(WishlistMoveReceipt x) => new(x.WishlistId, x.WishlistItemId,
        x.ProductId, x.VariantId, x.Quantity, x.ProductName, x.Sku, x.UnitPrice, x.Currency, x.PriceVersion,
        x.QuotedAtUtc, x.CartSubtotal, x.CompletedAtUtc);
}
