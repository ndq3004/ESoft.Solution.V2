using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ESoft.Payments.Service.Infrastructure;

public sealed class PaymentsDbContextFactory : IDesignTimeDbContextFactory<PaymentsDbContext>
{
    public PaymentsDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Payments") ?? throw new InvalidOperationException("Set ConnectionStrings__Payments before using EF tools.");
        return new PaymentsDbContext(new DbContextOptionsBuilder<PaymentsDbContext>().UseSqlServer(connection).Options);
    }
}
