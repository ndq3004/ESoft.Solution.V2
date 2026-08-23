using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ESoft.Promotions.Infrastructure;

public sealed class PromotionDbContextFactory : IDesignTimeDbContextFactory<PromotionDbContext>
{
    public PromotionDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Promotions")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=ESoft_Promotions;Trusted_Connection=True;TrustServerCertificate=True";
        return new PromotionDbContext(new DbContextOptionsBuilder<PromotionDbContext>().UseSqlServer(connection).Options);
    }
}
