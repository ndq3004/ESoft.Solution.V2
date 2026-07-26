using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace ESoft.P6.Tests;

public sealed class OperationalBaselineTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public OperationalBaselineTests(WebApplicationFactory<Program> factory)
    {
        _client = factory
            .WithWebHostBuilder(builder => builder
                .UseEnvironment("Production")
                .ConfigureLogging(logging => logging.ClearProviders()))
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });
    }

    [Fact]
    public async Task ResponsesContainSecurityHeaders()
    {
        var response = await _client.GetAsync("/api/v1/products");

        response.EnsureSuccessStatusCode();
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task ValidCorrelationIdIsPropagated()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/products");
        request.Headers.Add("X-Correlation-ID", "p6-test-correlation");

        var response = await _client.SendAsync(request);

        Assert.Equal("p6-test-correlation", response.Headers.GetValues("X-Correlation-ID").Single());
    }

    [Fact]
    public async Task UnsafeCorrelationIdIsNotReflected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/products");
        request.Headers.Add("X-Correlation-ID", new string('x', 65));

        var response = await _client.SendAsync(request);

        Assert.NotEqual(new string('x', 65), response.Headers.GetValues("X-Correlation-ID").Single());
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task OperationalHealthEndpointsAreAvailable(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }
}
