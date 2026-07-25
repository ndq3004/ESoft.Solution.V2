using ESoft.Identity.Application;
using ESoft.Identity.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ESoft.P3.Tests;

public sealed class IdentityMappingTests
{
    [Fact]
    public async Task IssuerAndSubjectResolveToStableInternalIdentity()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<IdentityDbContext>().UseSqlite(connection).Options;

        Guid internalPrincipalId;
        Guid? customerId;
        await using (var write = new IdentityDbContext(options))
        {
            await write.Database.EnsureCreatedAsync();
            var service = new IdentityMappingService(new EfExternalIdentityRepository(write));
            var provisioned = await service.ProvisionCustomerAsync(new ExternalPrincipalInput(
                "MicrosoftEntraExternalId", "https://issuer", "stable-subject",
                "first@example.test", "First Name"));
            internalPrincipalId = provisioned.InternalPrincipalId;
            customerId = provisioned.CustomerId;
        }

        await using var read = new IdentityDbContext(options);
        var resolved = await new IdentityMappingService(new EfExternalIdentityRepository(read))
            .ResolveAsync("https://issuer/", "stable-subject");

        Assert.NotNull(resolved);
        Assert.Equal(internalPrincipalId, resolved.InternalPrincipalId);
        Assert.Equal(customerId, resolved.CustomerId);
    }
}
