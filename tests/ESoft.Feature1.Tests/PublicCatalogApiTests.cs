using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ESoft.Commerce.Primitives;
using ESoft.Products.Domain;
using ESoft.Products.Infrastructure.Availability;
using ESoft.Products.Infrastructure.Persistence;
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

public sealed class PublicCatalogApiTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task V2ListReturnsOnlyPublishedProductsWithBoundedPagination()
    {
        await using var factory = new PublicCatalogApiFactory(Now);
        using var client = factory.CreateClient();
        var scenario = CatalogScenario.Create();
        await factory.SeedAsync(scenario.AllProducts);

        var upperBound = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v2/products?page=1&pageSize=500&categoryId={scenario.Category.Id}&brandId={scenario.Brand.Id}");
        var lowerBound = await client.GetFromJsonAsync<JsonElement>("/api/v2/products?page=1&pageSize=0");

        Assert.Equal(100, upperBound.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, upperBound.GetProperty("total").GetInt32());
        Assert.Equal(
            [scenario.Published.Id, scenario.SecondPublished.Id],
            upperBound.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));
        Assert.Equal(1, lowerBound.GetProperty("pageSize").GetInt32());
        Assert.Single(lowerBound.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task V2DetailContainsVariantsOptionsPricesImagesAndAvailabilityAsOf()
    {
        await using var factory = new PublicCatalogApiFactory(Now);
        using var client = factory.CreateClient();
        var scenario = CatalogScenario.Create();
        var availabilityAsOf = Now.AddMinutes(-1);
        await factory.SeedAsync(
            scenario.AllProducts,
            new VariantAvailabilityProjection(
                scenario.DefaultVariant.Id,
                scenario.DefaultVariant.Sku.Value,
                "InStock",
                3,
                availabilityAsOf,
                availabilityAsOf));

        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/v2/products/{scenario.Published.Id}");
        var variants = detail.GetProperty("variants").EnumerateArray().ToArray();
        var defaultVariant = variants.Single(item => item.GetProperty("id").GetGuid() == scenario.DefaultVariant.Id);

        Assert.Equal(scenario.Brand.Id, detail.GetProperty("brand").GetProperty("id").GetGuid());
        Assert.Equal(scenario.Category.Id, detail.GetProperty("categories")[0].GetProperty("id").GetGuid());
        Assert.Equal("Cotton", detail.GetProperty("attributes").GetProperty("Material").GetString());
        Assert.Equal("COLOR", detail.GetProperty("optionDefinitions")[0].GetProperty("key").GetString());
        Assert.Equal(scenario.DefaultVariant.Id, detail.GetProperty("defaultVariantId").GetGuid());
        Assert.Equal(scenario.ProductImage.Id, detail.GetProperty("images")[0].GetProperty("id").GetGuid());
        Assert.Equal(5, variants.Length);
        Assert.DoesNotContain(variants, item => item.GetProperty("id").GetGuid() == scenario.InactiveVariant.Id);
        Assert.Equal("Blue", defaultVariant.GetProperty("options").GetProperty("COLOR").GetString());
        Assert.Equal(25m, defaultVariant.GetProperty("unitPrice").GetDecimal());
        Assert.Equal("USD", defaultVariant.GetProperty("currency").GetString());
        Assert.Equal(scenario.DefaultPriceVersion, defaultVariant.GetProperty("priceVersion").GetGuid());
        Assert.Equal("InStock", defaultVariant.GetProperty("availability").GetString());
        Assert.Equal(availabilityAsOf, defaultVariant.GetProperty("availabilityAsOfUtc").GetDateTimeOffset());
        Assert.True(defaultVariant.GetProperty("isSellable").GetBoolean());
        Assert.Equal(scenario.VariantImage.Id, defaultVariant.GetProperty("images")[0].GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task V2DetailKeepsActiveVariantWithExpiredPriceAndReturnsNullablePriceFields()
    {
        await using var factory = new PublicCatalogApiFactory(Now.AddHours(2));
        using var client = factory.CreateClient();
        var scenario = CatalogScenario.Create();
        await factory.SeedAsync(scenario.AllProducts);

        var response = await client.GetAsync($"/api/v2/products/{scenario.Published.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<JsonElement>();
        var expired = detail.GetProperty("variants").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == scenario.ExpiringVariant.Id);

        Assert.Equal(JsonValueKind.Null, expired.GetProperty("unitPrice").ValueKind);
        Assert.Equal(JsonValueKind.Null, expired.GetProperty("currency").ValueKind);
        Assert.Equal(JsonValueKind.Null, expired.GetProperty("priceVersion").ValueKind);
        Assert.False(expired.GetProperty("isSellable").GetBoolean());
    }

    [Fact]
    public async Task DraftUnpublishedAndArchivedProductsReturn404Publicly()
    {
        await using var factory = new PublicCatalogApiFactory(Now);
        using var client = factory.CreateClient();
        var scenario = CatalogScenario.Create();
        await factory.SeedAsync(scenario.AllProducts);

        foreach (var product in new[] { scenario.Draft, scenario.Unpublished, scenario.Archived })
        {
            var v2 = await client.GetAsync($"/api/v2/products/{product.Id}");
            var v1 = await client.GetAsync($"/api/v1/products/{product.Id}");

            Assert.Equal(HttpStatusCode.NotFound, v2.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, v1.StatusCode);
        }
    }

    [Fact]
    public async Task UnknownStaleOrFutureAvailabilityIsNotSellable()
    {
        await using var factory = new PublicCatalogApiFactory(Now);
        using var client = factory.CreateClient();
        var scenario = CatalogScenario.Create();
        var staleAsOf = Now.AddMinutes(-6);
        var futureAsOf = Now.AddMinutes(1);
        await factory.SeedAsync(
            scenario.AllProducts,
            new VariantAvailabilityProjection(
                scenario.StaleVariant.Id,
                scenario.StaleVariant.Sku.Value,
                "InStock",
                1,
                staleAsOf,
                staleAsOf),
            new VariantAvailabilityProjection(
                scenario.UnknownVariant.Id,
                scenario.UnknownVariant.Sku.Value,
                "InStock",
                2,
                futureAsOf,
                futureAsOf));

        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/v2/products/{scenario.Published.Id}");
        var variants = detail.GetProperty("variants").EnumerateArray().ToArray();
        var stale = variants.Single(item => item.GetProperty("id").GetGuid() == scenario.StaleVariant.Id);
        var future = variants.Single(item => item.GetProperty("id").GetGuid() == scenario.UnknownVariant.Id);
        var missing = variants.Single(item => item.GetProperty("id").GetGuid() == scenario.DefaultVariant.Id);

        Assert.Equal("Unknown", stale.GetProperty("availability").GetString());
        Assert.Equal(staleAsOf, stale.GetProperty("availabilityAsOfUtc").GetDateTimeOffset());
        Assert.False(stale.GetProperty("isSellable").GetBoolean());
        Assert.Equal("Unknown", future.GetProperty("availability").GetString());
        Assert.Equal(futureAsOf, future.GetProperty("availabilityAsOfUtc").GetDateTimeOffset());
        Assert.False(future.GetProperty("isSellable").GetBoolean());
        Assert.Equal("Unknown", missing.GetProperty("availability").GetString());
        Assert.Equal(JsonValueKind.Null, missing.GetProperty("availabilityAsOfUtc").ValueKind);
        Assert.False(missing.GetProperty("isSellable").GetBoolean());
    }

    [Fact]
    public async Task V1PaginationMakesProductsBeyondFirstHundredReachable()
    {
        await using var factory = new PublicCatalogApiFactory(Now);
        using var client = factory.CreateClient();
        await factory.SeedAsync(CreatePublishedProducts(105));

        var response = await client.GetAsync("/api/v1/products?page=2&pageSize=100");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.EnsureSuccessStatusCode();
        Assert.Equal(105, body.GetProperty("total").GetInt32());
        Assert.Equal(
            [
                Guid.Parse("31000000-0000-0000-0000-000000000101"),
                Guid.Parse("31000000-0000-0000-0000-000000000102"),
                Guid.Parse("31000000-0000-0000-0000-000000000103"),
                Guid.Parse("31000000-0000-0000-0000-000000000104"),
                Guid.Parse("31000000-0000-0000-0000-000000000105")
            ],
            body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));
        Assert.Equal("2", response.Headers.GetValues("X-Page").Single());
        Assert.Equal("100", response.Headers.GetValues("X-Page-Size").Single());
        Assert.Equal("105", response.Headers.GetValues("X-Total-Count").Single());
        Assert.Contains("page=1", response.Headers.GetValues("Link").Single(value => value.Contains("rel=\"prev\"")));
    }

    [Fact]
    public async Task V1UsesExplicitDefaultVariantForSkuPriceAndCurrency()
    {
        await using var factory = new PublicCatalogApiFactory(Now);
        using var client = factory.CreateClient();
        var scenario = CatalogScenario.Create();
        await factory.SeedAsync(scenario.AllProducts);

        var response = await client.GetAsync($"/api/v1/products/{scenario.Published.Id}");
        var product = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(scenario.DefaultVariant.Sku.Value, product.GetProperty("sku").GetString());
        Assert.Equal(25m, product.GetProperty("price").GetDecimal());
        Assert.Equal("USD", product.GetProperty("currency").GetString());
        Assert.Equal("true", response.Headers.GetValues("Deprecation").Single());
    }

    [Fact]
    public async Task V1FailsClosedWhenDefaultVariantHasNoEffectivePrice()
    {
        var queryTime = Now.AddHours(2);
        await using var factory = new PublicCatalogApiFactory(queryTime);
        using var client = factory.CreateClient();
        var brand = new Brand(
            Guid.Parse("21000000-0000-0000-0000-000000000020"),
            "Legacy price brand",
            true);
        var category = new Category(
            Guid.Parse("21000000-0000-0000-0000-000000000021"),
            "Legacy price category",
            null,
            true,
            0);
        var variant = new ProductVariant(
            Guid.Parse("21000000-0000-0000-0000-000000000022"),
            new Sku("LEGACY-EXPIRED-001"),
            true,
            true,
            [new CatalogPrice(
                Guid.Parse("21000000-0000-0000-0000-000000000023"),
                new Money(19m, "USD"),
                Now.AddDays(-1),
                Now.AddHours(1))]);
        var product = new Product(
            Guid.Parse("21000000-0000-0000-0000-000000000024"),
            "Legacy expired price",
            "V2 nullable-price compatibility fixture",
            0m,
            true,
            brand,
            [category],
            category.Id,
            [],
            [variant],
            variant.Id,
            [new CatalogImage(
                Guid.Parse("21000000-0000-0000-0000-000000000025"),
                "https://assets.example.test/legacy-expired.jpg",
                "Legacy expired price",
                0)]);
        product.Publish(Now);
        await factory.SeedAsync([product]);

        using var list = await client.GetAsync("/api/v1/products");
        using var detail = await client.GetAsync($"/api/v1/products/{product.Id}");
        using var quote = await client.GetAsync($"/api/v1/products/{product.Id}/quote");
        var v2 = await GetRequiredJsonAsync(client, $"/api/v2/products/{product.Id}");

        list.EnsureSuccessStatusCode();
        var listBody = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(listBody.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, quote.StatusCode);
        Assert.Equal(
            JsonValueKind.Null,
            v2.GetProperty("variants")[0].GetProperty("unitPrice").ValueKind);
    }

    [Fact]
    public async Task QuoteReturnsProductVariantSkuPriceVersionCurrencyAndTimestamp()
    {
        await using var factory = new PublicCatalogApiFactory(Now);
        using var client = factory.CreateClient();
        var scenario = CatalogScenario.Create();
        await factory.SeedAsync(scenario.AllProducts);

        var quote = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v2/products/{scenario.Published.Id}/variants/{scenario.DefaultVariant.Id}/quote?atUtc={Uri.EscapeDataString(Now.ToString("O"))}");

        Assert.Equal(scenario.Published.Id, quote.GetProperty("productId").GetGuid());
        Assert.Equal(scenario.DefaultVariant.Id, quote.GetProperty("variantId").GetGuid());
        Assert.Equal(scenario.DefaultVariant.Sku.Value, quote.GetProperty("sku").GetString());
        Assert.Equal(25m, quote.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(scenario.DefaultPriceVersion, quote.GetProperty("priceVersion").GetGuid());
        Assert.Equal("USD", quote.GetProperty("currency").GetString());
        Assert.Equal(Now, quote.GetProperty("calculatedAtUtc").GetDateTimeOffset());
    }

    [Fact]
    public async Task VariantSnapshotBatchReturnsCurrentPublishedVariantAndOmitsMissingVariant()
    {
        await using var factory = new PublicCatalogApiFactory(Now);
        using var client = factory.CreateClient();
        var scenario = CatalogScenario.Create();
        var availabilityAsOf = Now.AddMinutes(-1);
        await factory.SeedAsync(
            scenario.AllProducts,
            new VariantAvailabilityProjection(
                scenario.DefaultVariant.Id,
                scenario.DefaultVariant.Sku.Value,
                "InStock",
                4,
                availabilityAsOf,
                availabilityAsOf));
        var missing = Guid.NewGuid();

        using var response = await client.PostAsJsonAsync("/api/v2/products/variant-snapshots", new
        {
            variantIds = new[] { scenario.DefaultVariant.Id, missing }
        });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var item = Assert.Single(payload.GetProperty("items").EnumerateArray());

        Assert.Equal(scenario.Published.Id, item.GetProperty("productId").GetGuid());
        Assert.Equal(scenario.DefaultVariant.Id, item.GetProperty("variantId").GetGuid());
        Assert.Equal(25m, item.GetProperty("unitPrice").GetDecimal());
        Assert.Equal("InStock", item.GetProperty("availability").GetString());
        Assert.True(item.GetProperty("isSellable").GetBoolean());
    }

    private sealed record CatalogScenario(
        Brand Brand,
        Category Category,
        Product Published,
        Product SecondPublished,
        Product Draft,
        Product Unpublished,
        Product Archived,
        ProductVariant DefaultVariant,
        ProductVariant StaleVariant,
        ProductVariant UnknownVariant,
        ProductVariant ExpiringVariant,
        ProductVariant InactiveVariant,
        CatalogImage ProductImage,
        CatalogImage VariantImage,
        Guid DefaultPriceVersion)
    {
        public Product[] AllProducts => [Published, SecondPublished, Draft, Unpublished, Archived];

        public static CatalogScenario Create()
        {
            var brand = new Brand(Guid.Parse("21000000-0000-0000-0000-000000000001"), "Public brand", true);
            var category = new Category(
                Guid.Parse("21000000-0000-0000-0000-000000000002"), "Public category", null, true, 0);
            var option = new ProductOptionDefinition(
                Guid.Parse("21000000-0000-0000-0000-000000000003"), "Color", "Color", 0);
            var productImage = new CatalogImage(
                Guid.Parse("21000000-0000-0000-0000-000000000004"),
                "https://assets.example.test/product.jpg", "Product", 0);
            var variantImage = new CatalogImage(
                Guid.Parse("21000000-0000-0000-0000-000000000005"),
                "https://assets.example.test/blue.jpg", "Blue", 0);
            var defaultPriceVersion = Guid.Parse("21000000-0000-0000-0000-000000000006");
            var first = Variant("PUBLIC-RED", "Red", 10m, Guid.Parse("21000000-0000-0000-0000-000000000007"));
            var defaultVariant = Variant("PUBLIC-BLUE", "Blue", 25m, defaultPriceVersion, [variantImage]);
            var staleVariant = Variant("PUBLIC-GREEN", "Green", 30m, Guid.Parse("21000000-0000-0000-0000-000000000008"));
            var unknownVariant = Variant("PUBLIC-BLACK", "Black", 40m, Guid.Parse("21000000-0000-0000-0000-000000000009"));
            var expiringVariant = Variant(
                "PUBLIC-YELLOW",
                "Yellow",
                45m,
                Guid.Parse("21000000-0000-0000-0000-000000000013"),
                effectiveToUtc: Now.AddHours(1));
            var inactiveVariant = Variant(
                "PUBLIC-WHITE", "White", 50m, Guid.Parse("21000000-0000-0000-0000-000000000010"), isActive: false);
            var published = Product(
                Guid.Parse("21000000-0000-0000-0000-000000000011"),
                "Published product",
                brand,
                category,
                productImage,
                [option],
                [first, defaultVariant, staleVariant, unknownVariant, expiringVariant, inactiveVariant],
                defaultVariant.Id,
                [new ProductAttribute("Material", "Cotton")]);
            published.Publish(Now);

            var secondVariant = SimpleVariant("SECOND-001", 15m);
            var secondPublished = Product(
                Guid.Parse("21000000-0000-0000-0000-000000000012"),
                "Second published",
                brand,
                category,
                new CatalogImage(Guid.NewGuid(), "https://assets.example.test/second.jpg", "Second", 0),
                [], [secondVariant], secondVariant.Id, []);
            secondPublished.Publish(Now);

            var draft = CompleteProduct("Draft", brand, category);
            var unpublished = CompleteProduct("Unpublished", brand, category);
            unpublished.Publish(Now);
            unpublished.Unpublish(Now.AddMinutes(1));
            var archived = CompleteProduct("Archived", brand, category);
            archived.Archive(Now);

            return new(
                brand, category, published, secondPublished, draft, unpublished, archived,
                defaultVariant, staleVariant, unknownVariant, expiringVariant, inactiveVariant,
                productImage, variantImage, defaultPriceVersion);

            ProductVariant Variant(
                string sku,
                string optionValue,
                decimal amount,
                Guid priceVersion,
                IEnumerable<CatalogImage>? images = null,
                bool isActive = true,
                DateTimeOffset? effectiveToUtc = null) =>
                new(
                    Guid.NewGuid(),
                    new Sku(sku),
                    isActive,
                    inStock: true,
                    [new CatalogPrice(priceVersion, new Money(amount, "USD"), Now.AddDays(-1), effectiveToUtc)],
                    [new VariantOptionValue(option.Id, optionValue)],
                    images);
        }

        private static Product CompleteProduct(string name, Brand brand, Category category)
        {
            var variant = SimpleVariant($"{name.ToUpperInvariant()}-001", 12m);
            return Product(
                Guid.NewGuid(), name, brand, category,
                new CatalogImage(Guid.NewGuid(), $"https://assets.example.test/{name.ToLowerInvariant()}.jpg", name, 0),
                [], [variant], variant.Id, []);
        }

        private static ProductVariant SimpleVariant(string sku, decimal amount) =>
            new(
                Guid.NewGuid(),
                new Sku(sku),
                true,
                true,
                [new CatalogPrice(Guid.NewGuid(), new Money(amount, "USD"), Now.AddDays(-1))]);

        private static Product Product(
            Guid id,
            string name,
            Brand brand,
            Category category,
            CatalogImage image,
            IEnumerable<ProductOptionDefinition> options,
            IEnumerable<ProductVariant> variants,
            Guid defaultVariantId,
            IEnumerable<ProductAttribute> attributes) =>
            new(
                id, name, $"{name} description", 4.5m, true,
                brand, [category], category.Id, options, variants, defaultVariantId, [image], attributes);
    }

    private static async Task<JsonElement> GetRequiredJsonAsync(HttpClient client, string uri)
    {
        using var response = await client.GetAsync(uri);
        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"GET {uri} returned {(int)response.StatusCode}: {responseBody}");
        return JsonSerializer.Deserialize<JsonElement>(responseBody);
    }

    private static Product[] CreatePublishedProducts(int count) =>
        Enumerable.Range(1, count).Select(index =>
        {
            var productId = Guid.Parse($"31000000-0000-0000-0000-{index:D12}");
            var variant = new ProductVariant(
                Guid.Parse($"32000000-0000-0000-0000-{index:D12}"),
                new Sku($"PAGED-{index:D3}"),
                true,
                true,
                [new CatalogPrice(
                    Guid.Parse($"33000000-0000-0000-0000-{index:D12}"),
                    new Money(index, "USD"),
                    Now.AddDays(-1))]);
            var product = new Product(
                productId,
                $"Paged product {index - 1:D3}",
                "Pagination regression product",
                $"Category {index:D3}",
                $"Brand {index:D3}",
                0m,
                true,
                [variant],
                $"https://assets.example.test/paged/{index:D3}.jpg");
            product.Publish(Now);
            return product;
        }).ToArray();
}

internal sealed class PublicCatalogApiFactory(DateTimeOffset now) : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Production").ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
            services.RemoveAll<DbContextOptions<ProductsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ProductsDbContext>>();
            services.RemoveAll<ProductsDbContext>();
            services.AddDbContext<ProductsDbContext>(options => options.UseSqlite(_connection));
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(now));

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<ProductsDbContext>().Database.EnsureCreated();
        });
    }

    public async Task SeedAsync(
        IEnumerable<Product> products,
        params VariantAvailabilityProjection[] availability)
    {
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        dbContext.Products.AddRange(products);
        dbContext.VariantAvailability.AddRange(availability);
        await dbContext.SaveChangesAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
