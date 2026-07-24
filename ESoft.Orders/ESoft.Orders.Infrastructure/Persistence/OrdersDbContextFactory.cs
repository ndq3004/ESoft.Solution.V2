using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ESoft.Orders.Infrastructure.Persistence;

public sealed class OrdersDbContextFactory : IDesignTimeDbContextFactory<OrdersDbContext>
{
    public OrdersDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Orders")
            ?? throw new InvalidOperationException("Set ConnectionStrings__Orders before using EF tools.");
        return new OrdersDbContext(new DbContextOptionsBuilder<OrdersDbContext>().UseSqlServer(connection).Options);
    }
}
