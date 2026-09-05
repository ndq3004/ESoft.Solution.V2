using ESoft.CRM.API.Contracts.V1;
using ESoft.CRM.API.Controllers;
using ESoft.CRM.Application.Wishlists;
using ESoft.CRM.Domain.Entities;
using ESoft.CRM.Infrastructure.Persistence;
using Esoft.Core.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ESoft.Feature7.Tests;

public sealed class WishlistApiTests
{
    [Fact]
    public async Task List_returns_only_authenticated_customers_wishlists()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        await using var fixture = await Fixture.Create(ownerId, otherId);
        fixture.Db.Wishlists.AddRange(Wishlist.Create(ownerId, "Mine"), Wishlist.Create(otherId, "Other"));
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.Controller(ownerId).List(default);
        var values = Assert.IsType<OkObjectResult>(result.Result).Value;
        var wishlists = Assert.IsAssignableFrom<IReadOnlyCollection<WishlistSummaryResponse>>(values);

        Assert.Single(wishlists);
        Assert.Equal("Mine", wishlists.Single().Name);
    }

    [Fact]
    public async Task Get_returns_not_found_for_another_customers_wishlist()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        await using var fixture = await Fixture.Create(ownerId, otherId);
        var other = Wishlist.Create(otherId, "Private");
        fixture.Db.Wishlists.Add(other);
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.Controller(ownerId).Get(other.Id, default);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Create_makes_first_list_default_and_idempotent_retry_returns_same_list()
    {
        var ownerId = Guid.NewGuid();
        await using var fixture = await Fixture.Create(ownerId);
        var controller = fixture.Controller(ownerId);

        var createdResult = await controller.Create(new CreateWishlistRequest("Saved"), default);
        var created = Assert.IsType<CreatedAtActionResult>(createdResult.Result);
        var wishlist = Assert.IsType<WishlistResponse>(created.Value);

        controller.ControllerContext.HttpContext.Request.Headers["Idempotency-Key"] = "create-saved";
        var retryResult = await controller.Create(new CreateWishlistRequest(" saved "), default);
        var retry = Assert.IsType<OkObjectResult>(retryResult.Result);
        var retriedWishlist = Assert.IsType<WishlistResponse>(retry.Value);

        Assert.True(wishlist.IsDefault);
        Assert.Equal(wishlist.Id, retriedWishlist.Id);
        Assert.Single(await fixture.Db.Wishlists.ToListAsync());
    }

    [Fact]
    public async Task Rename_requires_matching_etag()
    {
        var ownerId = Guid.NewGuid();
        await using var fixture = await Fixture.Create(ownerId);
        var wishlist = Wishlist.Create(ownerId, "Saved", true);
        fixture.Db.Wishlists.Add(wishlist);
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.Controller(ownerId).Rename(wishlist.Id, new RenameWishlistRequest("Later"), default);

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    [Fact]
    public async Task Get_enriches_found_items_and_marks_missing_items_explicitly()
    {
        var ownerId = Guid.NewGuid();
        await using var fixture = await Fixture.Create(ownerId);
        var wishlist = Wishlist.Create(ownerId, "Saved", true);
        var productId = Guid.NewGuid();
        var foundVariantId = Guid.NewGuid();
        var missingVariantId = Guid.NewGuid();
        wishlist.AddOrUpdateItem(productId, foundVariantId, 1, false, false);
        wishlist.AddOrUpdateItem(Guid.NewGuid(), missingVariantId, 1, false, false);
        fixture.Db.Wishlists.Add(wishlist);
        await fixture.Db.SaveChangesAsync();
        var snapshot = new WishlistVariantSnapshot(
            productId, foundVariantId, "Current product", "SKU-7C", 19.95m, "USD",
            Guid.NewGuid(), "InStock", DateTimeOffset.UtcNow, true, DateTimeOffset.UtcNow);

        var result = await fixture.Controller(ownerId, new FakeCatalog(snapshot)).Get(wishlist.Id, default);
        var response = Assert.IsType<WishlistResponse>(Assert.IsType<OkObjectResult>(result.Result).Value);

        var found = response.Items.Single(x => x.VariantId == foundVariantId);
        var missing = response.Items.Single(x => x.VariantId == missingVariantId);
        Assert.Equal("Available", found.CatalogStatus);
        Assert.Equal(19.95m, found.CurrentUnitPrice);
        Assert.Equal("InStock", found.Availability);
        Assert.True(found.IsSellable);
        Assert.Equal("Missing", missing.CatalogStatus);
        Assert.Null(missing.CurrentUnitPrice);
    }

    [Fact]
    public async Task Get_preserves_saved_items_when_products_is_unavailable()
    {
        var ownerId = Guid.NewGuid();
        await using var fixture = await Fixture.Create(ownerId);
        var wishlist = Wishlist.Create(ownerId, "Saved", true);
        wishlist.AddOrUpdateItem(Guid.NewGuid(), Guid.NewGuid(), 1, false, false);
        fixture.Db.Wishlists.Add(wishlist);
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.Controller(ownerId, new FakeCatalog(unavailable: true)).Get(wishlist.Id, default);
        var response = Assert.IsType<WishlistResponse>(Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Equal("ServiceUnavailable", Assert.Single(response.Items).CatalogStatus);
    }

    private sealed class Fixture(WriteDbContext db) : IAsyncDisposable
    {
        public WriteDbContext Db { get; } = db;

        public static async Task<Fixture> Create(params Guid[] customerIds)
        {
            var options = new DbContextOptionsBuilder<WriteDbContext>()
                .UseInMemoryDatabase($"feature7-{Guid.NewGuid():N}")
                .Options;
            var db = new WriteDbContext(options);
            db.Customers.AddRange(customerIds.Select(id => new Customer(id, $"Customer {id:N}", $"{id:N}@example.com")));
            await db.SaveChangesAsync();
            return new Fixture(db);
        }

        public WishlistsController Controller(Guid? customerId, IWishlistCatalogClient? catalog = null)
        {
            var controller = new WishlistsController(Db, new TestPrincipal(customerId), catalog ?? new FakeCatalog());
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
        }
    }

    private sealed class FakeCatalog : IWishlistCatalogClient
    {
        private readonly IReadOnlyDictionary<Guid, WishlistVariantSnapshot> snapshots;
        private readonly bool unavailable;

        public FakeCatalog(WishlistVariantSnapshot? snapshot = null, bool unavailable = false)
        {
            snapshots = snapshot is null
                ? new Dictionary<Guid, WishlistVariantSnapshot>()
                : new Dictionary<Guid, WishlistVariantSnapshot> { [snapshot.VariantId] = snapshot };
            this.unavailable = unavailable;
        }

        public Task<IReadOnlyDictionary<Guid, WishlistVariantSnapshot>> GetVariantSnapshotsAsync(
            IReadOnlyCollection<Guid> variantIds,
            CancellationToken cancellationToken) => unavailable
                ? throw new WishlistCatalogUnavailableException("Unavailable for test.")
                : Task.FromResult(snapshots);
    }

    private sealed class TestPrincipal(Guid? customerId) : ICurrentPrincipal
    {
        public bool IsAuthenticated => customerId.HasValue;
        public string? Subject => "feature7-test";
        public string? Issuer => "feature7-test";
        public Guid? InternalPrincipalId => customerId;
        public Guid? CustomerId => customerId;
    }
}
