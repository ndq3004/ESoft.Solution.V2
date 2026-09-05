using ESoft.CRM.Application.Wishlists;
using ESoft.CRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace ESoft.CRM.API.Wishlists;
public sealed class WishlistNotificationDispatcher(IServiceScopeFactory scopes, TimeProvider timeProvider) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested) { await DispatchAsync(stoppingToken); await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); }
    }
    internal async Task DispatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope(); 
        var db = scope.ServiceProvider.GetRequiredService<WriteDbContext>(); 
        var sender = scope.ServiceProvider.GetRequiredService<IWishlistNotificationSender>();
        var now = timeProvider.GetUtcNow(); 
        var pending = await db.WishlistNotificationOutbox
            .Where(x => x.Status == "Pending" && x.NextAttemptAtUtc <= now)
            .OrderBy(x => x.CreatedAtUtc).Take(20).ToListAsync(ct);
        foreach (var item in pending)
        {
            var customer = await db.Customers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == item.CustomerId, ct);
            var saved = await db.WishlistItems.AsNoTracking().SingleOrDefaultAsync(x => x.Id == item.WishlistItemId, ct);
            var allowed = customer is not null && saved is not null &&
             (item.ConditionKey.StartsWith("PriceDrop:") ? customer.WishlistPriceDropEmailsEnabled && saved.PriceDropAlertEnabled :
              customer.WishlistBackInStockEmailsEnabled && saved.BackInStockAlertEnabled);
            if (!allowed) { item.MarkSuppressed(); continue; }
            try { await sender.SendAsync(item.Id, item.Recipient, item.Subject, item.Body, ct); item.MarkSent(); } catch (Exception ex) when (ex is WishlistNotificationUnavailableException or HttpRequestException) { item.MarkFailed(ex.Message); }
        }
        if (pending.Count > 0) await db.SaveChangesAsync(ct);
    }
}
