using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using ESoft.Products.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Text.Json;

namespace ESoft.P1.Tests;

public sealed class ProductsApiTests : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client;
    public ProductsApiTests(ProductsApiFactory factory)
    {
        _client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    }

    [Fact]
    public async Task ListReturnsVersionedCatalogContract()
    {
        var response = await _client.GetAsync("/api/v1/products");
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ProductCollection>();
        Assert.NotNull(body);
        Assert.Equal(6, body.Total);
        Assert.Equal(body.Total, body.Items.Length);
    }

    [Fact]
    public async Task UnknownProductReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/v1/products/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task V1ResponsesAdvertiseV2Deprecation()
    {
        var response = await _client.GetAsync("/api/v1/products");

        response.EnsureSuccessStatusCode();
        Assert.Equal("true", response.Headers.GetValues("Deprecation").Single());
        Assert.Contains("</api/v2/products>; rel=\"successor-version\"", response.Headers.GetValues("Link"));
    }

    [Fact]
    public async Task OpenApiMarksV1ProductsAsDeprecated()
    {
        var response = await _client.GetAsync("/swagger/v1/swagger.json");
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        var document = JsonSerializer.Deserialize<JsonElement>(body);

        Assert.True(document.GetProperty("paths").GetProperty("/api/v1/products").GetProperty("get")
            .GetProperty("deprecated").GetBoolean());
    }

    private sealed record ProductCollection(ProductItem[] Items, int Total);
    private sealed record ProductItem(Guid Id, string Sku, string Name);
}

public sealed class ProductsApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public ProductsApiFactory() => _connection.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development").ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
            services.RemoveAll<DbContextOptions<ProductsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ProductsDbContext>>();
            services.RemoveAll<ProductsDbContext>();
            services.AddDbContext<ProductsDbContext>(options => options.UseSqlite(_connection));

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
            dbContext.Database.EnsureCreated();
            new CatalogSeeder(dbContext).SeedAsync(default).GetAwaiter().GetResult();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}
