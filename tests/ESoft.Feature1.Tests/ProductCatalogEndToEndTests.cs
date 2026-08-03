using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ESoft.Contracts.Common.V1;
using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Contracts.Products.V1.Events;
using ESoft.Products.Application;
using ESoft.Products.Application.Availability;
using ESoft.Products.Domain;
using ESoft.Products.Infrastructure.Messaging;
using ESoft.Products.Infrastructure.Persistence;
using ESoft.Search.Domain;
using ESoft.Search.Infrastructure;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ESoft.Feature1.Tests;

public sealed class ProductCatalogEndToEndTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid CorrelationId =
        Guid.Parse("90000000-0000-0000-0000-000000000001");
    private static readonly Guid ColorOptionId =
        Guid.Parse("90000000-0000-0000-0000-000000000002");
    private static readonly Guid ProductImageId =
        Guid.Parse("90000000-0000-0000-0000-000000000003");
    private static readonly Guid BluePriceId =
        Guid.Parse("90000000-0000-0000-0000-000000000004");
    private static readonly Guid RedPriceId =
        Guid.Parse("90000000-0000-0000-0000-000000000005");
    private static readonly Guid FutureBluePriceId =
        Guid.Parse("90000000-0000-0000-0000-000000000006");

    [Fact]
    public async Task AdministratorCatalogWorkflowReachesPublicInventoryAndSearchBoundaries()
    {
        await using var fixture = await ProductCatalogEndToEndFixture.CreateAsync(Now);
        using var client = fixture.CreateAdministratorClient();

        var brand = await MutateAsync(
            client,
            HttpMethod.Post,
            "/api/v1/admin/catalog/brands",
            new { displayName = "E2E Brand", isActive = true });
        var brandId = brand.GetProperty("id").GetGuid();

        var category = await MutateAsync(
            client,
            HttpMethod.Post,
            "/api/v1/admin/catalog/categories",
            new { displayName = "E2E Apparel", parentId = (Guid?)null, isActive = true, sortOrder = 1 });
        var categoryId = category.GetProperty("id").GetGuid();

        var created = await MutateAsync(
            client,
            HttpMethod.Post,
            "/api/v1/admin/catalog/products",
            new { name = "E2E Shirt", description = "Deterministic catalog workflow", brandId },
            idempotencyKey: "feature1-e2e-product-001");
        var productId = created.GetProperty("id").GetGuid();
        Assert.Equal(0, created.GetProperty("version").GetInt64());

        var updated = await MutateAsync(
            client,
            HttpMethod.Put,
            $"/api/v1/admin/catalog/products/{productId}",
            new
            {
                name = "E2E Shirt",
                description = "Deterministic catalog workflow",
                brandId,
                categoryIds = new[] { categoryId },
                primaryCategoryId = categoryId,
                attributes = new Dictionary<string, string> { ["Material"] = "Cotton" }
            },
            expectedVersion: 0);
        Assert.Equal(1, updated.GetProperty("version").GetInt64());

        var gallery = await MutateAsync(
            client,
            HttpMethod.Put,
            $"/api/v1/admin/catalog/products/{productId}/images",
            new
            {
                images = new[]
                {
                    new
                    {
                        id = ProductImageId,
                        assetUri = "https://assets.example.test/e2e-shirt.jpg",
                        altText = "E2E shirt",
                        displayOrder = 0,
                        contentType = "image/jpeg",
                        width = 1200,
                        height = 1200
                    }
                }
            },
            expectedVersion: 1);
        Assert.Equal(2, gallery.GetProperty("version").GetInt64());

        var options = await MutateAsync(
            client,
            HttpMethod.Put,
            $"/api/v1/admin/catalog/products/{productId}/options",
            new
            {
                options = new[]
                {
                    new { id = ColorOptionId, key = "Color", displayName = "Color", displayOrder = 0 }
                }
            },
            expectedVersion: 2);
        Assert.Equal(3, options.GetProperty("version").GetInt64());

        var blueVariant = await AddVariantAsync(client, productId, 3, "E2E-SHIRT-BLUE", "Blue", isDefault: true);
        var blueVariantId = blueVariant.GetProperty("id").GetGuid();
        Assert.Equal(4, blueVariant.GetProperty("version").GetInt64());
        Assert.Equal(
            5,
            (await SchedulePriceAsync(client, productId, blueVariantId, 4, BluePriceId, 25m, Now.AddDays(-1)))
            .GetProperty("version").GetInt64());

        var redVariant = await AddVariantAsync(client, productId, 5, "E2E-SHIRT-RED", "Red", isDefault: false);
        var redVariantId = redVariant.GetProperty("id").GetGuid();
        Assert.Equal(6, redVariant.GetProperty("version").GetInt64());
        Assert.Equal(
            7,
            (await SchedulePriceAsync(client, productId, redVariantId, 6, RedPriceId, 27m, Now.AddDays(-1)))
            .GetProperty("version").GetInt64());

        var published = await MutateAsync(
            client,
            HttpMethod.Post,
            $"/api/v1/admin/catalog/products/{productId}/lifecycle",
            new { target = ProductLifecycle.Published, occurredAtUtc = Now },
            expectedVersion: 7);
        Assert.Equal(8, published.GetProperty("version").GetInt64());
        Assert.True(await fixture.Harness.Consumed.Any<ProductPublished>(context =>
            context.Context.Message.ProductId == productId &&
            context.Context.Message.AggregateVersion == 8));

        var unknownDetail = await GetRequiredJsonAsync(client, $"/api/v2/products/{productId}");
        var unknownBlue = Variant(unknownDetail, blueVariantId);
        Assert.Equal("Unknown", unknownBlue.GetProperty("availability").GetString());
        Assert.False(unknownBlue.GetProperty("isSellable").GetBoolean());

        var availability = new VariantAvailabilityChanged(
            MessageIdentity.Create(blueVariantId, "availability:1"),
            CorrelationId,
            productId,
            blueVariantId,
            "E2E-SHIRT-BLUE",
            AvailabilityVersion: 1,
            InStock: true,
            OccurredAtUtc: Now);
        await fixture.Harness.Bus.Publish(
            availability,
            context =>
            {
                context.MessageId = availability.MessageId;
                context.CorrelationId = CorrelationId;
            });
        Assert.True(await fixture.Harness.Consumed.Any<VariantAvailabilityChanged>(context =>
            context.Context.Message.MessageId == availability.MessageId));

        var availableDetail = await GetRequiredJsonAsync(client, $"/api/v2/products/{productId}");
        var availableBlue = Variant(availableDetail, blueVariantId);
        Assert.Equal("InStock", availableBlue.GetProperty("availability").GetString());
        Assert.True(availableBlue.GetProperty("isSellable").GetBoolean());

        var futurePrice = await SchedulePriceAsync(
            client,
            productId,
            blueVariantId,
            8,
            FutureBluePriceId,
            29m,
            Now.AddDays(1));
        Assert.Equal(9, futurePrice.GetProperty("version").GetInt64());
        Assert.True(await fixture.Harness.Published.Any<VariantBasePriceChanged>(publishedMessage =>
            publishedMessage.Context.Message.ProductId == productId &&
            publishedMessage.Context.Message.BasePrice.PriceVersion == FutureBluePriceId &&
            publishedMessage.Context.Message.BasePrice.Amount == 29m));

        var unpublished = await MutateAsync(
            client,
            HttpMethod.Post,
            $"/api/v1/admin/catalog/products/{productId}/lifecycle",
            new { target = ProductLifecycle.Unpublished, occurredAtUtc = Now.AddMinutes(1) },
            expectedVersion: 9);
        Assert.Equal(10, unpublished.GetProperty("version").GetInt64());
        Assert.True(await fixture.Harness.Consumed.Any<ProductUnpublished>(context =>
            context.Context.Message.ProductId == productId &&
            context.Context.Message.AggregateVersion == 10));

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v2/products/{productId}")).StatusCode);
        Assert.DoesNotContain(await fixture.SearchDocumentsAsync(), document => document.ProductId == productId);
    }

    private static Task<JsonElement> AddVariantAsync(
        HttpClient client,
        Guid productId,
        long expectedVersion,
        string sku,
        string color,
        bool isDefault) => MutateAsync(
        client,
        HttpMethod.Post,
        $"/api/v1/admin/catalog/products/{productId}/variants",
        new
        {
            sku,
            optionValues = new Dictionary<Guid, string> { [ColorOptionId] = color },
            isDefault
        },
        expectedVersion);

    private static Task<JsonElement> SchedulePriceAsync(
        HttpClient client,
        Guid productId,
        Guid variantId,
        long expectedVersion,
        Guid priceVersion,
        decimal amount,
        DateTimeOffset effectiveFromUtc) => MutateAsync(
        client,
        HttpMethod.Post,
        $"/api/v1/admin/catalog/products/{productId}/variants/{variantId}/prices",
        new
        {
            priceVersion,
            amount,
            currency = "USD",
            effectiveFromUtc,
            effectiveToUtc = (DateTimeOffset?)null
        },
        expectedVersion);

    private static async Task<JsonElement> MutateAsync(
        HttpClient client,
        HttpMethod method,
        string uri,
        object body,
        long? expectedVersion = null,
        string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(method, uri)
        {
            Content = JsonContent.Create(body)
        };
        if (expectedVersion is { } version)
            request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        if (idempotencyKey is not null)
            request.Headers.Add("Idempotency-Key", idempotencyKey);

        using var response = await client.SendAsync(request);
        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{method} {uri} returned {(int)response.StatusCode}: {responseBody}");
        return JsonSerializer.Deserialize<JsonElement>(responseBody);
    }

    private static async Task<JsonElement> GetRequiredJsonAsync(HttpClient client, string uri)
    {
        using var response = await client.GetAsync(uri);
        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"GET {uri} returned {(int)response.StatusCode}: {responseBody}");
        return JsonSerializer.Deserialize<JsonElement>(responseBody);
    }

    private static JsonElement Variant(JsonElement detail, Guid variantId) =>
        detail.GetProperty("variants").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == variantId);
}

internal sealed class ProductCatalogEndToEndFixture : IAsyncDisposable
{
    private readonly SqliteConnection _keepAlive;
    private readonly ServiceProvider _messagingServices;
    private readonly ProductCatalogEndToEndApiFactory _apiFactory;

    private ProductCatalogEndToEndFixture(
        SqliteConnection keepAlive,
        ServiceProvider messagingServices,
        ITestHarness harness,
        IProductSearchIndex searchIndex,
        DateTimeOffset now)
    {
        _keepAlive = keepAlive;
        _messagingServices = messagingServices;
        Harness = harness;
        SearchIndex = searchIndex;
        _apiFactory = new ProductCatalogEndToEndApiFactory(
            keepAlive.ConnectionString,
            harness.Bus,
            now);
    }

    public ITestHarness Harness { get; }
    private IProductSearchIndex SearchIndex { get; }

    public static async Task<ProductCatalogEndToEndFixture> CreateAsync(DateTimeOffset now)
    {
        const string connectionString = "Data Source=Feature1ProductCatalogE2E;Mode=Memory;Cache=Shared";
        var keepAlive = new SqliteConnection(connectionString);
        await keepAlive.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ProductsDbContext>(options => options.UseSqlite(connectionString));
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(now));
        services.AddScoped<AvailabilityProjectionService>();
        services.AddSingleton<IProductSearchIndex, InMemoryProductSearchIndex>();
        services.AddMassTransitTestHarness(config =>
        {
            config.AddConsumer<VariantAvailabilityChangedConsumer>();
            config.AddProductCatalogSearchConsumers();
            config.AddConfigureEndpointsCallback((context, _, endpoint) =>
                endpoint.UseProductCatalogSearchEndpointPolicies(context));
        });
        var messagingServices = services.BuildServiceProvider(validateScopes: true);

        await using (var scope = messagingServices.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<ProductsDbContext>().Database.EnsureCreatedAsync();

        var harness = messagingServices.GetRequiredService<ITestHarness>();
        await harness.Start();
        return new ProductCatalogEndToEndFixture(
            keepAlive,
            messagingServices,
            harness,
            messagingServices.GetRequiredService<IProductSearchIndex>(),
            now);
    }

    public HttpClient CreateAdministratorClient()
    {
        var client = _apiFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.RoleHeader, "Administrator");
        client.DefaultRequestHeaders.Add("X-Correlation-ID", ProductCatalogEndToEndTestsCorrelation.Value);
        return client;
    }

    public Task<IReadOnlyCollection<SearchProduct>> SearchDocumentsAsync() =>
        SearchIndex.SearchAsync(new ProductSearch(null, null, null, null, null, null));

    public async ValueTask DisposeAsync()
    {
        await _apiFactory.DisposeAsync();
        await Harness.Stop();
        await _messagingServices.DisposeAsync();
        await _keepAlive.DisposeAsync();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

internal sealed class ProductCatalogEndToEndApiFactory(
    string connectionString,
    IPublishEndpoint publishEndpoint,
    DateTimeOffset now) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production").ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
            services.RemoveAll<DbContextOptions<ProductsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ProductsDbContext>>();
            services.RemoveAll<ProductsDbContext>();
            services.AddDbContext<ProductsDbContext>(options => options.UseSqlite(connectionString));
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new ProductCatalogEndToEndFixedTimeProvider(now));
            services.RemoveAll<ICatalogIntegrationEventPublisher>();
            services.AddScoped<ICatalogIntegrationEventPublisher>(_ =>
                new CatalogIntegrationEventPublisher(publishEndpoint));
            services.AddAuthentication(TestAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName,
                    _ => { });
        });
    }
}

internal sealed class ProductCatalogEndToEndFixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal static class ProductCatalogEndToEndTestsCorrelation
{
    public const string Value = "90000000-0000-0000-0000-000000000001";
}
