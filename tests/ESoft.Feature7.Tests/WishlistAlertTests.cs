using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Contracts.Products.V1.Events;
using ESoft.CRM.Domain.Entities;
using ESoft.CRM.Infrastructure.Messaging;
using ESoft.CRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;
namespace ESoft.Feature7.Tests;
public sealed class WishlistAlertTests
{
 [Fact] public async Task Price_drop_after_baseline_creates_one_outbox_and_duplicate_event_is_ignored()
 {
  await using var f=await Fixture.Create(true,true);var service=new WishlistAlertService(f.Db);
  await service.HandleAsync(Price(f,1,20m),default);Assert.Empty(await f.Db.WishlistNotificationOutbox.ToListAsync());
  var drop=Price(f,2,15m);await service.HandleAsync(drop,default);await service.HandleAsync(drop,default);
  Assert.Single(await f.Db.WishlistNotificationOutbox.ToListAsync());Assert.Equal(2,await f.Db.WishlistEventReceipts.CountAsync());
 }
 [Fact] public async Task Back_in_stock_after_out_of_stock_baseline_creates_alert()
 {
  await using var f=await Fixture.Create(true,true);var service=new WishlistAlertService(f.Db);
  await service.HandleAsync(Availability(f,1,false),default);await service.HandleAsync(Availability(f,2,true),default);
  Assert.Equal("A saved item is back in stock",(await f.Db.WishlistNotificationOutbox.SingleAsync()).Subject);
 }
 [Fact] public async Task Revoked_consent_suppresses_alert_but_updates_baseline()
 {
  await using var f=await Fixture.Create(false,false);var service=new WishlistAlertService(f.Db);
  await service.HandleAsync(Price(f,1,20m),default);await service.HandleAsync(Price(f,2,10m),default);
  Assert.Empty(await f.Db.WishlistNotificationOutbox.ToListAsync());Assert.Equal(10m,(await f.Db.WishlistItems.SingleAsync()).LastObservedUnitPrice);
 }
 private static VariantBasePriceChanged Price(Fixture f,long version,decimal amount)=>new(Guid.NewGuid(),Guid.NewGuid(),f.ProductId,version,DateTimeOffset.UtcNow,f.VariantId,new(Guid.NewGuid(),amount,"USD",DateTimeOffset.UtcNow,null),new(f.ProductId,"Product","", "Published",true,null,[],null,[],[],null,[],[],DateTimeOffset.UtcNow));
 private static VariantAvailabilityChanged Availability(Fixture f,long version,bool stock)=>new(Guid.NewGuid(),Guid.NewGuid(),f.ProductId,f.VariantId,"SKU",version,stock,DateTimeOffset.UtcNow);
 private sealed class Fixture: IAsyncDisposable
 {
  private Fixture(WriteDbContext db,Guid productId,Guid variantId){Db=db;ProductId=productId;VariantId=variantId;}
  public WriteDbContext Db{get;}public Guid ProductId{get;}public Guid VariantId{get;}
  public static async Task<Fixture>Create(bool priceConsent,bool stockConsent){var db=new WriteDbContext(new DbContextOptionsBuilder<WriteDbContext>().UseInMemoryDatabase($"alerts-{Guid.NewGuid():N}").Options);var cid=Guid.NewGuid();var c=new Customer(cid,"Customer","alerts@example.com");c.UpdatePreferences("en",false,priceConsent,stockConsent);db.Customers.Add(c);var w=Wishlist.Create(cid,"Saved",true);var p=Guid.NewGuid();var v=Guid.NewGuid();w.AddOrUpdateItem(p,v,1,true,true);db.Wishlists.Add(w);await db.SaveChangesAsync();return new(db,p,v);}
  public async ValueTask DisposeAsync()=>await Db.DisposeAsync();
 }
}
