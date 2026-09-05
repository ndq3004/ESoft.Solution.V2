using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Contracts.Products.V1.Events;
using ESoft.CRM.Domain.Entities;
using ESoft.CRM.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace ESoft.CRM.Infrastructure.Messaging;

public sealed class WishlistAlertService(WriteDbContext db)
{
    public Task HandleAsync(VariantBasePriceChanged message, CancellationToken ct) => HandlePriceAsync(message, ct);
    public Task HandleAsync(VariantAvailabilityChanged message, CancellationToken ct) => HandleAvailabilityAsync(message, ct);

    private async Task HandlePriceAsync(VariantBasePriceChanged message, CancellationToken ct)
    {
        if (await db.WishlistEventReceipts.AnyAsync(x=>x.Id==message.MessageId,ct)) return;
        var items=await db.WishlistItems.Where(x=>x.VariantId==message.VariantId).ToListAsync(ct);
        var customers=await Customers(items,ct);
        foreach(var item in items)
        {
            var dropped=item.ObservePrice(message.BasePrice.Amount,message.BasePrice.Currency,message.AggregateVersion);
            if(!dropped||!item.PriceDropAlertEnabled||!customers.TryGetValue(item.WishlistId,out var customer)||!customer.WishlistPriceDropEmailsEnabled) continue;
            AddOutbox(customer,item,$"PriceDrop:{item.Id:N}:{message.AggregateVersion}","Price drop on a saved item",$"{message.Product.Name} is now {message.BasePrice.Currency} {message.BasePrice.Amount:0.00}.");
        }
        db.WishlistEventReceipts.Add(new(message.MessageId,nameof(VariantBasePriceChanged))); await db.SaveChangesAsync(ct);
    }

    private async Task HandleAvailabilityAsync(VariantAvailabilityChanged message, CancellationToken ct)
    {
        if (await db.WishlistEventReceipts.AnyAsync(x=>x.Id==message.MessageId,ct)) return;
        var items=await db.WishlistItems.Where(x=>x.VariantId==message.VariantId).ToListAsync(ct);
        var customers=await Customers(items,ct);
        foreach(var item in items)
        {
            var back=item.ObserveAvailability(message.InStock,message.AvailabilityVersion);
            if(!back||!item.BackInStockAlertEnabled||!customers.TryGetValue(item.WishlistId,out var customer)||!customer.WishlistBackInStockEmailsEnabled) continue;
            AddOutbox(customer,item,$"BackInStock:{item.Id:N}:{message.AvailabilityVersion}","A saved item is back in stock",$"Saved item {message.Sku} is back in stock.");
        }
        db.WishlistEventReceipts.Add(new(message.MessageId,nameof(VariantAvailabilityChanged))); await db.SaveChangesAsync(ct);
    }

    private async Task<Dictionary<Guid,Customer>> Customers(IReadOnlyCollection<WishlistItem> items,CancellationToken ct)
    {
        var wishlistIds=items.Select(x=>x.WishlistId).Distinct().ToArray();
        var owners=await db.Wishlists.AsNoTracking().Where(x=>wishlistIds.Contains(x.Id)).Select(x=>new{x.Id,x.CustomerId}).ToListAsync(ct);
        var customerIds=owners.Select(x=>x.CustomerId).Distinct().ToArray();
        var byId=await db.Customers.AsNoTracking().Where(x=>customerIds.Contains(x.Id)).ToDictionaryAsync(x=>x.Id,ct);
        return owners.Where(x=>byId.ContainsKey(x.CustomerId)).ToDictionary(x=>x.Id,x=>byId[x.CustomerId]);
    }
    private void AddOutbox(Customer customer,WishlistItem item,string key,string subject,string body)
    { if(!db.WishlistNotificationOutbox.Local.Any(x=>x.ConditionKey==key)) db.WishlistNotificationOutbox.Add(new(customer.Id,item.Id,key,customer.Email,subject,body)); }
}

public sealed class VariantBasePriceChangedWishlistConsumer(WishlistAlertService service):IConsumer<VariantBasePriceChanged>
{public Task Consume(ConsumeContext<VariantBasePriceChanged> context)=>service.HandleAsync(context.Message,context.CancellationToken);}
public sealed class VariantAvailabilityChangedWishlistConsumer(WishlistAlertService service):IConsumer<VariantAvailabilityChanged>
{public Task Consume(ConsumeContext<VariantAvailabilityChanged> context)=>service.HandleAsync(context.Message,context.CancellationToken);}
