using ESoft.Cart.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Cart.Infrastructure.Persistence;

public sealed class EfCartRepository(CartDbContext dbContext) : ICartRepository
{
    public async Task<ShoppingCart?> GetAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Carts.AsNoTracking().Include(cart => cart.Lines)
            .SingleOrDefaultAsync(cart => cart.CustomerId == customerId, cancellationToken);
        return record is null ? null : ToDomain(record);
    }

    public async Task SaveAsync(ShoppingCart cart, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Carts.Include(item => item.Lines)
            .SingleOrDefaultAsync(item => item.CustomerId == cart.CustomerId, cancellationToken);
        if (record is null)
        {
            record = new CartRecord { CustomerId = cart.CustomerId, Version = 1 };
            dbContext.Carts.Add(record);
        }
        else
        {
            record.Version++;
            dbContext.CartLines.RemoveRange(record.Lines);
        }

        record.UpdatedAtUtc = DateTimeOffset.UtcNow;
        record.Lines = cart.Items.Select(item => new CartLineRecord
        {
            CustomerId = cart.CustomerId, ProductId = item.ProductId, VariantId = item.VariantId,
            Sku = item.Sku, ProductName = item.ProductName, UnitPrice = item.UnitPrice,
            Currency = item.Currency, PriceVersion = item.PriceVersion, QuotedAtUtc = item.QuotedAtUtc,
            Quantity = item.Quantity
        }).ToList();
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static ShoppingCart ToDomain(CartRecord record)
    {
        var cart = new ShoppingCart(record.CustomerId);
        foreach (var item in record.Lines)
            cart.SetItem(item.ProductId, item.VariantId, item.Sku, item.ProductName, item.UnitPrice,
                item.Currency, item.PriceVersion, item.QuotedAtUtc, item.Quantity);
        return cart;
    }
}
