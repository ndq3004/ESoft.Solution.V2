using System.Net;
using ESoft.Products.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace ESoft.P6.Tests;

public sealed class OperationalBaselineTests : IClassFixture<OperationalProductsApiFactory>
{
    private readonly HttpClient _client;

    public OperationalBaselineTests(OperationalProductsApiFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    [Fact]
    public async Task ResponsesContainSecurityHeaders()
    {
        var response = await _client.GetAsync("/health/live");

        response.EnsureSuccessStatusCode();
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task ValidCorrelationIdIsPropagated()
    {
        var supplied = Guid.Parse("11111111-2222-3333-4444-555555555555");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-ID", supplied.ToString("B").ToUpperInvariant());

        var response = await _client.SendAsync(request);

        Assert.Equal(supplied.ToString("D"), response.Headers.GetValues("X-Correlation-ID").Single());
    }

    [Fact]
    public async Task UnsafeCorrelationIdIsNotReflected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-ID", new string('x', 65));

        var response = await _client.SendAsync(request);

        Assert.True(Guid.TryParse(response.Headers.GetValues("X-Correlation-ID").Single(), out _));
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task OperationalHealthEndpointsAreAvailable(string path)
    {
        var response = await _client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"{path} returned {(int)response.StatusCode}: {body}");
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }
}

public sealed class OperationalProductsApiFactory : WebApplicationFactory<Program>
{
    private const string ConnectionString =
        "Data Source=P6OperationalProducts;Mode=Memory;Cache=Shared";
    private readonly SqliteConnection _keepAlive = new(ConnectionString);

    public OperationalProductsApiFactory()
    {
        _keepAlive.Open();
        using var db = new ProductsDbContext(
            new DbContextOptionsBuilder<ProductsDbContext>().UseSqlite(ConnectionString).Options);
        db.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing")
            .UseSetting("Messaging:Transport", "InMemory")
            .ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ProductsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ProductsDbContext>>();
            services.RemoveAll<ProductsDbContext>();
            services.AddDbContext<ProductsDbContext>(options => options.UseSqlite(ConnectionString));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _keepAlive.Dispose();
    }
}
