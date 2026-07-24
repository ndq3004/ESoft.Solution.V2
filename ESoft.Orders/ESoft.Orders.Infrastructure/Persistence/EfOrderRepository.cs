using ESoft.Orders.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Orders.Infrastructure.Persistence;

public sealed class EfOrderRepository(OrdersDbContext dbContext) : IOrderRepository
{
    public async Task AddAsync(Order order, CancellationToken cancellationToken)
    {
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<Order?> GetAsync(Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Orders
            .Include(x => x.Lines)
            .Include(x => x.StatusHistory)
            .SingleOrDefaultAsync(x => x.Id == orderId, cancellationToken);

    public async Task UpdateAsync(Order order, CancellationToken cancellationToken)
    {
        var latestHistory = order.StatusHistory.Last();
        dbContext.Entry(latestHistory).State = EntityState.Added;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
