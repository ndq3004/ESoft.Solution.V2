using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ESoft.CRM.Infrastructure.Persistence;

public sealed class WriteDbContextFactory : IDesignTimeDbContextFactory<WriteDbContext>
{
    public WriteDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__CRM")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=ESoft_CRM;Trusted_Connection=True;TrustServerCertificate=True";
        return new WriteDbContext(new DbContextOptionsBuilder<WriteDbContext>().UseSqlServer(connection).Options);
    }
}
