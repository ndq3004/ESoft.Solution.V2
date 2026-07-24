using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace ESoft.P1.Tests;

public sealed class ProductsApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    public ProductsApiTests(WebApplicationFactory<Program> factory) => _client = factory
        .WithWebHostBuilder(builder => builder.UseEnvironment("Production").ConfigureLogging(logging => logging.ClearProviders()))
        .CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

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

    private sealed record ProductCollection(ProductItem[] Items, int Total);
    private sealed record ProductItem(Guid Id, string Sku, string Name);
}
