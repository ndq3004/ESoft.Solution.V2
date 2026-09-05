using ESoft.CRM.API.Contracts.V1;
using ESoft.CRM.Domain.Entities;
using ESoft.CRM.Application.Wishlists;
using ESoft.CRM.Infrastructure.Persistence;
using Esoft.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ESoft.CRM.API.Controllers;

[ApiController, Route("api/v1/customers/me/wishlists"), Authorize]
public sealed class WishlistsController(WriteDbContext db, ICurrentPrincipal principal, IWishlistCatalogClient catalog) : ControllerBase
{
    private const int MaxWishlistsPerCustomer = 10;
    private const int MaxItemsPerWishlist = 200;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<WishlistSummaryResponse>>> List(CancellationToken ct)
    {
        if (principal.CustomerId is not { } customerId) return Forbid();
        var results = await db.Wishlists.AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.IsDefault).ThenBy(x => x.CreatedAtUtc)
            .Select(x => new WishlistSummaryResponse(x.Id, x.Name, x.IsDefault, x.Items.Count, x.Version))
            .ToListAsync(ct);
        return Ok(results);
    }

    [HttpGet("{wishlistId:guid}")]
    public async Task<ActionResult<WishlistResponse>> Get(Guid wishlistId, CancellationToken ct)
    {
        var wishlist = await Owned(wishlistId, false, ct);
        if (wishlist is null) return NotFound();
        SetEtag(wishlist.Version);
        try
        {
            var snapshots = await catalog.GetVariantSnapshotsAsync(wishlist.Items.Select(x => x.VariantId).ToArray(), ct);
            return Ok(ToResponse(wishlist, snapshots));
        }
        catch (WishlistCatalogUnavailableException)
        {
            return Ok(ToResponse(wishlist, catalogUnavailable: true));
        }
    }

    [HttpPost]
    public async Task<ActionResult<WishlistResponse>> Create(CreateWishlistRequest request, CancellationToken ct)
    {
        if (principal.CustomerId is not { } customerId) return Forbid();
        if (!await db.Customers.AsNoTracking().AnyAsync(x => x.Id == customerId, ct)) return NotFound();

        string normalizedName;
        try { normalizedName = Wishlist.NormalizeName(request.Name); }
        catch (ArgumentException exception) { return ValidationProblemFor(nameof(request.Name), exception.Message); }

        var existing = await db.Wishlists.Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.CustomerId == customerId && x.NormalizedName == normalizedName, ct);
        if (existing is not null)
        {
            if (!Request.Headers.ContainsKey("Idempotency-Key")) return ConflictProblem("A wishlist with this name already exists.");
            SetEtag(existing.Version);
            return Ok(ToResponse(existing));
        }

        var count = await db.Wishlists.CountAsync(x => x.CustomerId == customerId, ct);
        if (count >= MaxWishlistsPerCustomer) return ConflictProblem($"A customer can have at most {MaxWishlistsPerCustomer} wishlists.");

        var wishlist = Wishlist.Create(customerId, request.Name, count == 0);
        db.Wishlists.Add(wishlist);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return ConflictProblem("The wishlist could not be created because the name or default list changed concurrently."); }

        SetEtag(wishlist.Version);
        return CreatedAtAction(nameof(Get), new { wishlistId = wishlist.Id }, ToResponse(wishlist));
    }

    [HttpPut("{wishlistId:guid}")]
    public async Task<ActionResult<WishlistResponse>> Rename(Guid wishlistId, RenameWishlistRequest request, CancellationToken ct)
    {
        var wishlist = await Owned(wishlistId, true, ct);
        if (wishlist is null) return NotFound();
        if (!Matches(wishlist.Version)) return Stale();
        try
        {
            wishlist.Rename(request.Name);
            await db.SaveChangesAsync(ct);
        }
        catch (ArgumentException exception) { return ValidationProblemFor(nameof(request.Name), exception.Message); }
        catch (DbUpdateConcurrencyException) { return Stale(); }
        catch (DbUpdateException) { return ConflictProblem("A wishlist with this name already exists."); }
        SetEtag(wishlist.Version);
        return Ok(ToResponse(wishlist));
    }

    [HttpDelete("{wishlistId:guid}")]
    public async Task<IActionResult> Delete(Guid wishlistId, CancellationToken ct)
    {
        if (principal.CustomerId is not { } customerId) return Forbid();
        var wishlist = await Owned(wishlistId, true, ct);
        if (wishlist is null) return NotFound();
        if (!Matches(wishlist.Version)) return Stale();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var wasDefault = wishlist.IsDefault;
        db.Wishlists.Remove(wishlist);
        try
        {
            await db.SaveChangesAsync(ct);
            if (wasDefault)
            {
                var replacement = await db.Wishlists
                    .Where(x => x.CustomerId == customerId)
                    .OrderBy(x => x.CreatedAtUtc)
                    .FirstOrDefaultAsync(ct);
                if (replacement is not null)
                {
                    replacement.MakeDefault();
                    await db.SaveChangesAsync(ct);
                }
            }
            await transaction.CommitAsync(ct);
            return NoContent();
        }
        catch (DbUpdateConcurrencyException) { await transaction.RollbackAsync(ct); return Stale(); }
        catch (DbUpdateException) { await transaction.RollbackAsync(ct); return ConflictProblem("The default wishlist changed concurrently."); }
    }

    [HttpPut("{wishlistId:guid}/items/{variantId:guid}")]
    public async Task<ActionResult<WishlistItemResponse>> UpsertItem(Guid wishlistId, Guid variantId, UpsertWishlistItemRequest request, CancellationToken ct)
    {
        if (request.ProductId == Guid.Empty) return ValidationProblemFor(nameof(request.ProductId), "Product id is required.");
        var wishlist = await Owned(wishlistId, true, ct);
        if (wishlist is null) return NotFound();
        var existing = wishlist.Items.SingleOrDefault(x => x.VariantId == variantId);
        if (existing is not null && !Matches(existing.Version)) return Stale();
        if (existing is null && wishlist.Items.Count >= MaxItemsPerWishlist)
            return ConflictProblem($"A wishlist can contain at most {MaxItemsPerWishlist} items.");

        try
        {
            var item = wishlist.AddOrUpdateItem(request.ProductId, variantId, request.DesiredQuantity, request.PriceDropAlertEnabled, request.BackInStockAlertEnabled);
            await db.SaveChangesAsync(ct);
            SetEtag(item.Version);
            return existing is null
                ? CreatedAtAction(nameof(Get), new { wishlistId }, ToResponse(item))
                : Ok(ToResponse(item));
        }
        catch (ArgumentException exception) { return ValidationProblemFor("item", exception.Message); }
        catch (InvalidOperationException exception) { return ConflictProblem(exception.Message); }
        catch (DbUpdateConcurrencyException) { return Stale(); }
        catch (DbUpdateException) { return ConflictProblem("The item changed concurrently."); }
    }

    [HttpDelete("{wishlistId:guid}/items/{itemId:guid}")]
    public async Task<IActionResult> RemoveItem(Guid wishlistId, Guid itemId, CancellationToken ct)
    {
        var wishlist = await Owned(wishlistId, true, ct);
        if (wishlist is null) return NotFound();
        var item = wishlist.Items.SingleOrDefault(x => x.Id == itemId);
        if (item is null) return NotFound();
        if (!Matches(item.Version)) return Stale();
        wishlist.RemoveItem(itemId);
        try { await db.SaveChangesAsync(ct); return NoContent(); }
        catch (DbUpdateConcurrencyException) { return Stale(); }
    }

    private async Task<Wishlist?> Owned(Guid wishlistId, bool tracked, CancellationToken ct)
    {
        if (principal.CustomerId is not { } customerId) return null;
        IQueryable<Wishlist> query = db.Wishlists.Include(x => x.Items);
        if (!tracked) query = query.AsNoTracking();
        return await query.SingleOrDefaultAsync(x => x.Id == wishlistId && x.CustomerId == customerId, ct);
    }

    private bool Matches(long version) => Request.Headers.IfMatch.Any(x => x?.Trim('"') == version.ToString());
    private void SetEtag(long version) => Response.Headers.ETag = $"\"{version}\"";
    private ActionResult Stale() => ConflictProblem("The resource was changed by another request.");
    private ActionResult ConflictProblem(string detail) => Conflict(new ProblemDetails { Title = "Wishlist conflict", Detail = detail, Status = StatusCodes.Status409Conflict });
    private ActionResult ValidationProblemFor(string key, string message) => BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { [key] = [message] }));
    private static WishlistResponse ToResponse(
        Wishlist x,
        IReadOnlyDictionary<Guid, WishlistVariantSnapshot>? snapshots = null,
        bool catalogUnavailable = false) =>
        new(x.Id, x.Name, x.IsDefault, x.Items.OrderBy(i => i.SavedAtUtc)
            .Select(item => ToResponse(item, snapshots, catalogUnavailable)).ToArray(), x.Version);

    private static WishlistItemResponse ToResponse(
        WishlistItem x,
        IReadOnlyDictionary<Guid, WishlistVariantSnapshot>? snapshots = null,
        bool catalogUnavailable = false)
    {
        if (catalogUnavailable)
            return Basic(x, "ServiceUnavailable");
        if (snapshots is null)
            return Basic(x, "NotRequested");
        if (!snapshots.TryGetValue(x.VariantId, out var snapshot))
            return Basic(x, "Missing");
        if (snapshot.ProductId != x.ProductId)
            return Basic(x, "ProductMismatch");
        return new WishlistItemResponse(
            x.Id, x.ProductId, x.VariantId, x.DesiredQuantity, x.PriceDropAlertEnabled,
            x.BackInStockAlertEnabled, x.SavedAtUtc, x.Version, "Available",
            snapshot.ProductName, snapshot.Sku, snapshot.UnitPrice, snapshot.Currency,
            snapshot.PriceVersion, snapshot.Availability, snapshot.AvailabilityAsOfUtc,
            snapshot.IsSellable, snapshot.CalculatedAtUtc);
    }

    private static WishlistItemResponse Basic(WishlistItem x, string status) => new(
        x.Id, x.ProductId, x.VariantId, x.DesiredQuantity, x.PriceDropAlertEnabled,
        x.BackInStockAlertEnabled, x.SavedAtUtc, x.Version, status);
}
