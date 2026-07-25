using ESoft.Orders.Application;

namespace ESoft.Orders.Infrastructure.Persistence;

public sealed class EfOrderUnitOfWork(OrdersDbContext db) : IOrderUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);
}
