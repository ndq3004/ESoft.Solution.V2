using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ESoft.Shippings.Worker.Infrastructure;

public sealed class ShippingDbContextFactory : IDesignTimeDbContextFactory<ShippingDbContext>
{
    public ShippingDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Shipping") ?? throw new InvalidOperationException("Set ConnectionStrings__Shipping before using EF tools.");
        return new ShippingDbContext(new DbContextOptionsBuilder<ShippingDbContext>().UseSqlServer(connection).Options);
    }
}
