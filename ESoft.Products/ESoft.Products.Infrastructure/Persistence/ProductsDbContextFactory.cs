using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ESoft.Products.Infrastructure.Persistence;

public sealed class ProductsDbContextFactory : IDesignTimeDbContextFactory<ProductsDbContext>
{
    public ProductsDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Products")
            ?? throw new InvalidOperationException("Set ConnectionStrings__Products before using EF tools.");
        return new ProductsDbContext(
            new DbContextOptionsBuilder<ProductsDbContext>().UseSqlServer(connection).Options);
    }
}
