using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using ESoft.Products.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace ESoft.Feature1.Tests;

public sealed class ProductsApiStartupTests
{
    [Fact]
    public async Task DefaultConfigurationStartsLiveHealthEndpointWithoutSqlConnection()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("00:00:59")]
    [InlineData("01:00:01")]
    public void AvailabilityMaximumAgeOutsideSupportedRangePreventsStartup(string maximumAge)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["CatalogAvailability:MaximumAge"] = maximumAge
                })));

        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }

    [Fact]
    public async Task DevelopmentCatalogSeedRequiresExplicitOptIn()
    {
        await using (var disabled = new SeedProductsApiFactory(seedEnabled: false))
        {
            using var client = disabled.CreateClient();
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
            Assert.Equal(0, await disabled.ProductCountAsync());
        }

        await using (var enabled = new SeedProductsApiFactory(seedEnabled: true))
        {
            using var client = enabled.CreateClient();
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
            Assert.Equal(6, await enabled.ProductCountAsync());
        }
    }
}

internal sealed class SeedProductsApiFactory : WebApplicationFactory<Program>
{
    private readonly bool _seedEnabled;
    private readonly string _connectionString;
    private readonly SqliteConnection _keepAlive;

    public SeedProductsApiFactory(bool seedEnabled)
    {
        _seedEnabled = seedEnabled;
        _connectionString = $"Data Source=Feature1Seed{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
        using var db = new ProductsDbContext(
            new DbContextOptionsBuilder<ProductsDbContext>().UseSqlite(_connectionString).Options);
        db.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["CatalogSeed:Enabled"] = _seedEnabled.ToString()
            }));
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
            services.RemoveAll<DbContextOptions<ProductsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ProductsDbContext>>();
            services.RemoveAll<ProductsDbContext>();
            services.AddDbContext<ProductsDbContext>(options => options.UseSqlite(_connectionString));
        });
    }

    public async Task<int> ProductCountAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ProductsDbContext>().Products.CountAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _keepAlive.Dispose();
    }
}
