using ESoft.Orders.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Orders.Infrastructure.Persistence;

public sealed class EfOrderRepository(OrdersDbContext dbContext) : IOrderRepository
{
    public Task AddAsync(Order order, CancellationToken cancellationToken)
    {
        dbContext.Orders.Add(order);
        return Task.CompletedTask;
    }

    public Task<Order?> GetAsync(Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Orders
            .Include(x => x.Lines)
            .Include(x => x.StatusHistory)
            .SingleOrDefaultAsync(x => x.Id == orderId, cancellationToken);

    public Task UpdateAsync(Order order, CancellationToken cancellationToken)
    {
        var latestHistory = order.StatusHistory.Last();
        dbContext.Entry(latestHistory).State = EntityState.Added;
        return Task.CompletedTask;
    }
}
