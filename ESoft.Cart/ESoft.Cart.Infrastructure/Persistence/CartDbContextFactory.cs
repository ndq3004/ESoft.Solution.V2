using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ESoft.Cart.Infrastructure.Persistence;

public sealed class CartDbContextFactory : IDesignTimeDbContextFactory<CartDbContext>
{
    public CartDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Cart")
            ?? throw new InvalidOperationException("Set ConnectionStrings__Cart before using EF tools.");
        return new CartDbContext(new DbContextOptionsBuilder<CartDbContext>().UseSqlServer(connection).Options);
    }
}
