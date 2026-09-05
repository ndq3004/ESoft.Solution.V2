using ESoft.CRM.API.Controllers;
using ESoft.CRM.API.Contracts.V1;
using ESoft.CRM.Application.Wishlists;
using ESoft.CRM.Domain.Entities;
using ESoft.CRM.Infrastructure.Persistence;
using Esoft.Core.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ESoft.Feature7.Tests;

public sealed class WishlistMoveToCartTests
{
    [Fact] public async Task Success_moves_current_variant_removes_item_and_stores_receipt()
    {
        await using var f = await Fixture.Create();
        var result = await f.Controller().Move(f.Wishlist.Id, f.Item.Id, default);
        var body = Assert.IsType<MoveWishlistItemToCartResponse>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(f.Item.VariantId, body.VariantId);
        Assert.Empty((await f.Db.Wishlists.Include(x => x.Items).SingleAsync()).Items);
        Assert.Single(await f.Db.WishlistMoveReceipts.ToListAsync());
        Assert.Equal(1, f.Cart.Calls);
    }

    [Fact] public async Task Retry_returns_receipt_without_calling_cart_again()
    {
        await using var f = await Fixture.Create();
        await f.Controller().Move(f.Wishlist.Id, f.Item.Id, default);
        var retry = await f.Controller().Move(f.Wishlist.Id, f.Item.Id, default);
        Assert.IsType<OkObjectResult>(retry.Result);
        Assert.Equal(1, f.Cart.Calls);
    }

    [Fact] public async Task Unavailable_variant_keeps_item_and_does_not_call_cart()
    {
        await using var f = await Fixture.Create(sellable: false);
        var result = await f.Controller().Move(f.Wishlist.Id, f.Item.Id, default);
        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Single((await f.Db.Wishlists.Include(x => x.Items).SingleAsync()).Items);
        Assert.Equal(0, f.Cart.Calls);
    }

    [Fact] public async Task Cart_failure_keeps_item_and_does_not_store_receipt()
    {
        await using var f = await Fixture.Create(cartUnavailable: true);
        var result = await f.Controller().Move(f.Wishlist.Id, f.Item.Id, default);
        Assert.Equal(503, Assert.IsType<ObjectResult>(result.Result).StatusCode);
        Assert.Single((await f.Db.Wishlists.Include(x => x.Items).SingleAsync()).Items);
        Assert.Empty(await f.Db.WishlistMoveReceipts.ToListAsync());
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private Fixture(WriteDbContext db, Guid customerId, Wishlist wishlist, WishlistItem item, FakeCatalog catalog, FakeCart cart)
        { Db=db; CustomerId=customerId; Wishlist=wishlist; Item=item; Catalog=catalog; Cart=cart; }
        public WriteDbContext Db { get; } public Guid CustomerId { get; } public Wishlist Wishlist { get; }
        public WishlistItem Item { get; } public FakeCatalog Catalog { get; } public FakeCart Cart { get; }
        public static async Task<Fixture> Create(bool sellable=true, bool cartUnavailable=false)
        {
            var options=new DbContextOptionsBuilder<WriteDbContext>().UseInMemoryDatabase($"move-{Guid.NewGuid():N}").Options;
            var db=new WriteDbContext(options); var customerId=Guid.NewGuid(); db.Customers.Add(new Customer(customerId,"Customer","move@example.com"));
            var wishlist=Wishlist.Create(customerId,"Saved",true); var item=wishlist.AddOrUpdateItem(Guid.NewGuid(),Guid.NewGuid(),2,false,false);
            db.Wishlists.Add(wishlist); await db.SaveChangesAsync();
            var snapshot=new WishlistVariantSnapshot(item.ProductId,item.VariantId,"Product","SKU",10m,"USD",Guid.NewGuid(),sellable?"InStock":"OutOfStock",DateTimeOffset.UtcNow,sellable,DateTimeOffset.UtcNow);
            return new(db,customerId,wishlist,item,new FakeCatalog(snapshot),new FakeCart(customerId,cartUnavailable));
        }
        public WishlistMovesController Controller()
        {
            var c=new WishlistMovesController(Db,new Principal(CustomerId),Catalog,Cart);
            c.ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext()};
            c.Request.Headers["Idempotency-Key"]="move-1"; return c;
        }
        public async ValueTask DisposeAsync()=>await Db.DisposeAsync();
    }
    private sealed class FakeCatalog(WishlistVariantSnapshot snapshot):IWishlistCatalogClient
    { public Task<IReadOnlyDictionary<Guid,WishlistVariantSnapshot>> GetVariantSnapshotsAsync(IReadOnlyCollection<Guid> ids,CancellationToken ct)=>Task.FromResult<IReadOnlyDictionary<Guid,WishlistVariantSnapshot>>(new Dictionary<Guid,WishlistVariantSnapshot>{{snapshot.VariantId,snapshot}}); }
    private sealed class FakeCart(Guid customerId,bool unavailable):IWishlistCartClient
    { public int Calls{get;private set;} public Task<WishlistCartResult> SetItemAsync(Guid c,Guid p,Guid v,int q,string k,CancellationToken ct){Calls++;if(unavailable)throw new WishlistCartUnavailableException("down");return Task.FromResult(new WishlistCartResult(customerId,p,v,q,"Product","SKU",10m,"USD",Guid.NewGuid(),DateTimeOffset.UtcNow,20m));} }
    private sealed class Principal(Guid customerId):ICurrentPrincipal
    { public bool IsAuthenticated=>true; public string? Subject=>"test"; public string? Issuer=>"test"; public Guid? InternalPrincipalId=>customerId; public Guid? CustomerId=>customerId; }
}
