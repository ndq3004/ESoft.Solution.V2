using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Esoft.Core.Security;
using ESoft.Products.Application;
using ESoft.Products.Domain;
using ESoft.Products.Infrastructure.Auditing;
using ESoft.Products.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace ESoft.Feature1.Tests;

public sealed class CatalogAdminApiTests
{
    [Theory]
    [InlineData("Administrator", HttpStatusCode.Created)]
    [InlineData("Customer", HttpStatusCode.Forbidden)]
    [InlineData("Support", HttpStatusCode.Forbidden)]
    public async Task CreateProductRequiresCatalogManage(string role, HttpStatusCode expected)
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient(role);

        var response = await PostCreateProductAsync(
            client,
            $"auth-{role}",
            new { name = $"{role} product", description = "Administrative catalog test", brandId = (Guid?)null });

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task CreateProductRequiresIdempotencyKey()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");

        var response = await client.PostAsJsonAsync(
            "/api/v1/admin/catalog/products",
            new { name = "Missing key", description = "Description", brandId = (Guid?)null });
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("IDEMPOTENCY_KEY_REQUIRED", problem.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("contains whitespace")]
    [InlineData("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public async Task CreateProductRejectsMalformedIdempotencyKey(string key)
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");

        var response = await PostCreateProductAsync(
            client,
            key,
            new { name = "Malformed key", description = "Description", brandId = (Guid?)null });
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("IDEMPOTENCY_KEY_INVALID", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ReplayingCreateWithSameKeyAndPayloadReturnsOriginalProduct()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        const string key = "create-replay-001";
        var body = new { name = "Replay product", description = "Same request", brandId = (Guid?)null };

        var firstResponse = await PostCreateProductAsync(client, key, body);
        var replayResponse = await PostCreateProductAsync(client, key, body);
        var first = await firstResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();
        var replay = await replayResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, replayResponse.StatusCode);
        Assert.Equal(first, replay);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Single(await db.Products.ToListAsync());
        Assert.Single(await db.CatalogAudit.Where(record => record.Action == "ProductCreated").ToListAsync());
        Assert.Single(await db.ProductCommandReceipts.ToListAsync());
    }

    [Fact]
    public async Task ReplayingCreateKeyWithDifferentPayloadReturnsIdempotencyConflict()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        const string key = "create-conflict-001";
        var first = await PostCreateProductAsync(
            client,
            key,
            new { name = "Original", description = "Description", brandId = (Guid?)null });

        var conflict = await PostCreateProductAsync(
            client,
            key,
            new { name = "Changed", description = "Description", brandId = (Guid?)null });
        var problem = await conflict.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal("PRODUCT_CREATE_IDEMPOTENCY_CONFLICT", problem.GetProperty("code").GetString());
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Single(await db.Products.ToListAsync());
        Assert.Single(await db.CatalogAudit.Where(record => record.Action == "ProductCreated").ToListAsync());
        Assert.Single(await db.ProductCommandReceipts.ToListAsync());
    }

    [Fact]
    public async Task PublishIncompleteProductReturns422WithAllViolationCodes()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var product = await CreateProductAsync(client, "Incomplete product");
        using var request = VersionedPost(
            $"/api/v1/admin/catalog/products/{product.Id}/lifecycle",
            product.Version,
            new { target = "Published", occurredAtUtc = ProductFixture.Now });

        var response = await client.SendAsync(request);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var codes = problem.GetProperty("violations")
            .EnumerateArray()
            .Select(violation => violation.GetProperty("code").GetString()!)
            .ToArray();
        Assert.Equal(
            [
                "PRODUCT_BRAND_REQUIRED",
                "PRODUCT_PRIMARY_CATEGORY_REQUIRED",
                "PRODUCT_IMAGE_REQUIRED",
                "PRODUCT_ACTIVE_VARIANT_REQUIRED",
                "PRODUCT_DEFAULT_VARIANT_COUNT_INVALID"
            ],
            codes);
    }

    [Fact]
    public async Task StaleIfMatchReturns409WithCurrentVersion()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var product = await CreateProductAsync(client, "Versioned product");
        using var request = VersionedPost(
            $"/api/v1/admin/catalog/products/{product.Id}/lifecycle",
            product.Version + 4,
            new { target = "Archived", occurredAtUtc = ProductFixture.Now });

        var response = await client.SendAsync(request);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(product.Version, problem.GetProperty("currentVersion").GetInt64());
    }

    [Fact]
    public async Task DuplicateGlobalSkuReturns409()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var first = await CreateProductAsync(client, "First product");
        var second = await CreateProductAsync(client, "Second product");

        var firstVariant = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{first.Id}/variants",
            first.Version,
            new { sku = " global-001 ", optionValues = new Dictionary<Guid, string>(), isDefault = true });
        firstVariant.EnsureSuccessStatusCode();
        var duplicate = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{second.Id}/variants",
            second.Version,
            new { sku = "GLOBAL-001", optionValues = new Dictionary<Guid, string>(), isDefault = true });
        var problem = await duplicate.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("PRODUCT_SKU_GLOBAL_DUPLICATE", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task DatabaseUniqueSkuConflictReturns409AfterPrecheckRace()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var first = await CreateProductAsync(client, "Race winner");
        var second = await CreateProductAsync(client, "Race loser");
        var winner = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{first.Id}/variants",
            first.Version,
            new { sku = RaceProductRepository.RaceSku, optionValues = new Dictionary<Guid, string>(), isDefault = true });
        winner.EnsureSuccessStatusCode();

        var loser = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{second.Id}/variants",
            second.Version,
            new { sku = RaceProductRepository.RaceSku, optionValues = new Dictionary<Guid, string>(), isDefault = true });
        var problem = await loser.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Conflict, loser.StatusCode);
        Assert.Equal("PRODUCT_SKU_GLOBAL_DUPLICATE", problem.GetProperty("code").GetString());
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Single(await dbContext.Variants.Where(variant => variant.Sku == new Sku(RaceProductRepository.RaceSku)).ToListAsync());
        Assert.DoesNotContain(await dbContext.CatalogAudit
            .Where(record => record.EntityId == second.Id)
            .ToListAsync(), record => record.Action == "VariantAdded");
    }

    [Fact]
    public async Task NonGuidCorrelationHeaderIsCanonicalizedAcrossResponseAuditAndPublisher()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        client.DefaultRequestHeaders.Add("X-Correlation-ID", "catalog-change_123");

        var response = await PostCreateProductAsync(
            client,
            "correlated-product-001",
            new { name = "Correlated product", description = "Description", brandId = (Guid?)null });
        var product = await response.Content.ReadFromJsonAsync<CatalogMutationResponse>();

        response.EnsureSuccessStatusCode();
        Assert.True(Guid.TryParse(response.Headers.GetValues("X-Correlation-ID").Single(), out var canonical));
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        var audit = await dbContext.CatalogAudit.SingleAsync(record =>
            record.EntityId == product!.Id && record.Action == "ProductCreated");
        using var payload = JsonDocument.Parse(audit.Payload);
        Assert.Equal(canonical, payload.RootElement.GetProperty("CorrelationId").GetGuid());
        var publisher = factory.Services.GetRequiredService<RecordingCatalogPublisher>();
        Assert.Contains(canonical, publisher.CorrelationIds);
        Assert.Contains(canonical.ToString("D"), factory.TelemetryCorrelationIds);
    }

    [Fact]
    public async Task LifecycleAndPriceMutationWritesAuditRecord()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var product = await CreateProductAsync(client, "Audited product");
        var variantResponse = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/variants",
            product.Version,
            new { sku = "AUDIT-001", optionValues = new Dictionary<Guid, string>(), isDefault = true });
        variantResponse.EnsureSuccessStatusCode();
        var variant = await variantResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();
        Assert.NotNull(variant);

        var priceResponse = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/variants/{variant.Id}/prices",
            variant.Version,
            new
            {
                priceVersion = Guid.Parse("40000000-0000-0000-0000-000000000001"),
                amount = 25m,
                currency = "USD",
                effectiveFromUtc = ProductFixture.Now,
                effectiveToUtc = (DateTimeOffset?)null
            });
        priceResponse.EnsureSuccessStatusCode();
        var priced = await priceResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();
        Assert.NotNull(priced);

        var lifecycleResponse = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/lifecycle",
            priced.Version,
            new { target = "Archived", occurredAtUtc = ProductFixture.Now.AddMinutes(1) });
        lifecycleResponse.EnsureSuccessStatusCode();

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        var auditRecords = await dbContext.CatalogAudit
            .Where(record => record.EntityId == product.Id)
            .ToListAsync();

        Assert.Contains(auditRecords, record => record.Action == "BasePriceScheduled");
        Assert.Contains(auditRecords, record => record.Action == "LifecycleChanged");
        Assert.All(auditRecords, record => Assert.Equal(CatalogAdminApiFactory.ActorId, record.ActorId));
    }

    [Fact]
    public async Task UpdateProductReplacesDetailsTaxonomyAndAttributesAtomically()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var brand = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/brands", new
        {
            displayName = "Updated brand",
            isActive = true
        });
        var category = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/categories", new
        {
            displayName = "Updated category",
            parentId = (Guid?)null,
            isActive = true,
            sortOrder = 0
        });
        var product = await CreateProductAsync(client, "Before update");

        var response = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}",
            product.Version,
            new
            {
                name = " After update ",
                description = " Updated description ",
                brandId = brand.Id,
                categoryIds = new[] { category.Id },
                primaryCategoryId = category.Id,
                attributes = new Dictionary<string, string>
                {
                    [" material "] = " Cotton ",
                    ["Fit"] = "Regular"
                }
            });
        var updated = await response.Content.ReadFromJsonAsync<CatalogMutationResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal(1, updated.Version);
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ESoft.Products.Domain.IProductRepository>();
        var reloaded = await repository.GetAsync(product.Id, forUpdate: false, default);
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Equal("After update", reloaded!.Name);
        Assert.Equal(brand.Id, reloaded.BrandId);
        Assert.Equal(category.Id, reloaded.PrimaryCategoryId);
        Assert.Equal(["FIT", "MATERIAL"], reloaded.Attributes.Select(attribute => attribute.NormalizedKey).Order());
        Assert.Single(await dbContext.CatalogAudit
            .Where(record => record.EntityId == product.Id && record.Action == "ProductUpdated")
            .ToListAsync());
    }

    [Fact]
    public async Task DuplicateAttributeKeysReturn422()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var brand = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/brands", new
        {
            displayName = "Attribute brand",
            isActive = true
        });
        var category = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/categories", new
        {
            displayName = "Attribute category",
            parentId = (Guid?)null,
            isActive = true,
            sortOrder = 0
        });
        var product = await CreateProductAsync(client, "Duplicate attributes");

        var response = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}",
            product.Version,
            new
            {
                name = "Duplicate attributes",
                description = "Description",
                brandId = brand.Id,
                categoryIds = new[] { category.Id },
                primaryCategoryId = category.Id,
                attributes = new Dictionary<string, string>
                {
                    ["Material"] = "Cotton",
                    [" material "] = "Linen"
                }
            });
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(
            "PRODUCT_ATTRIBUTE_KEY_DUPLICATE",
            problem.GetProperty("violations")[0].GetProperty("code").GetString());
    }

    [Fact]
    public async Task StaleUpdateProductReturns409WithCurrentVersion()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var product = await CreateProductAsync(client, "Stale update");

        var response = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}",
            product.Version + 1,
            new
            {
                name = "Stale update",
                description = "Description",
                brandId = Guid.NewGuid(),
                categoryIds = Array.Empty<Guid>(),
                primaryCategoryId = Guid.NewGuid(),
                attributes = new Dictionary<string, string>()
            });
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(product.Version, problem.GetProperty("currentVersion").GetInt64());
    }

    [Fact]
    public async Task DuplicateSubmittedCategoryIdsReturn422()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var brand = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/brands", new
        {
            displayName = "Duplicate category brand",
            isActive = true
        });
        var category = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/categories", new
        {
            displayName = "Duplicate submitted category",
            parentId = (Guid?)null,
            isActive = true,
            sortOrder = 0
        });
        var product = await CreateProductAsync(client, "Duplicate category product");

        var response = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}",
            product.Version,
            new
            {
                name = "Duplicate category product",
                description = "Description",
                brandId = brand.Id,
                categoryIds = new[] { category.Id, category.Id },
                primaryCategoryId = category.Id,
                attributes = new Dictionary<string, string>()
            });
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(
            "PRODUCT_CATEGORY_DUPLICATE",
            problem.GetProperty("violations")[0].GetProperty("code").GetString());
    }

    [Fact]
    public async Task EmptyAttributeKeyReturns422()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var brand = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/brands", new
        {
            displayName = "Empty key brand",
            isActive = true
        });
        var category = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/categories", new
        {
            displayName = "Empty key category",
            parentId = (Guid?)null,
            isActive = true,
            sortOrder = 0
        });
        var product = await CreateProductAsync(client, "Empty attribute key");

        var response = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}",
            product.Version,
            new
            {
                name = "Empty attribute key",
                description = "Description",
                brandId = brand.Id,
                categoryIds = new[] { category.Id },
                primaryCategoryId = category.Id,
                attributes = new Dictionary<string, string> { [" "] = "value" }
            });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task ReplacingExistingAttributeSetRetainsKeysAndUpdatesValues()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var brand = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/brands", new
        {
            displayName = "Repeated update brand",
            isActive = true
        });
        var category = await CreateTaxonomyAsync(client, "/api/v1/admin/catalog/categories", new
        {
            displayName = "Repeated update category",
            parentId = (Guid?)null,
            isActive = true,
            sortOrder = 0
        });
        var product = await CreateProductAsync(client, "Repeated update");
        var body = new
        {
            name = "Repeated update",
            description = "Description",
            brandId = brand.Id,
            categoryIds = new[] { category.Id },
            primaryCategoryId = category.Id,
            attributes = new Dictionary<string, string> { ["Material"] = "Cotton" }
        };
        var firstResponse = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}",
            product.Version,
            body);
        var first = await firstResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();
        firstResponse.EnsureSuccessStatusCode();

        var secondResponse = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}",
            first!.Version,
            body with { attributes = new Dictionary<string, string> { [" material "] = "Linen" } });

        secondResponse.EnsureSuccessStatusCode();
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ESoft.Products.Domain.IProductRepository>();
        var reloaded = await repository.GetAsync(product.Id, forUpdate: false, default);
        Assert.Equal("Linen", Assert.Single(reloaded!.Attributes).Value);
    }

    [Fact]
    public async Task WholeGalleryReplacementPersistsAndAuditsOncePerCommand()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var product = await CreateProductAsync(client, "Gallery product");
        var productImages = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/images",
            product.Version,
            new
            {
                images = new[]
                {
                    ImageBody("95000000-0000-0000-0000-000000000002", 1),
                    ImageBody("95000000-0000-0000-0000-000000000001", 0)
                }
            });
        var imaged = await productImages.Content.ReadFromJsonAsync<CatalogMutationResponse>();
        productImages.EnsureSuccessStatusCode();
        Assert.NotNull(imaged);
        var variantResponse = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/variants",
            imaged.Version,
            new { sku = "GALLERY-API", optionValues = new Dictionary<Guid, string>(), isDefault = true });
        var variant = await variantResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();
        variantResponse.EnsureSuccessStatusCode();
        Assert.NotNull(variant);

        var variantImages = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/variants/{variant.Id}/images",
            variant.Version,
            new { images = new[] { ImageBody("95000000-0000-0000-0000-000000000003", 0) } });
        var completed = await variantImages.Content.ReadFromJsonAsync<CatalogMutationResponse>();

        variantImages.EnsureSuccessStatusCode();
        Assert.Equal(3, completed!.Version);
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ESoft.Products.Domain.IProductRepository>();
        var reloaded = await repository.GetAsync(product.Id, forUpdate: false, default);
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Equal([0, 1], reloaded!.Images.Select(image => image.DisplayOrder));
        Assert.Single(reloaded.Variants.Single().Images);
        Assert.Single(await dbContext.CatalogAudit
            .Where(record => record.EntityId == product.Id && record.Action == "ProductGalleryReplaced")
            .ToListAsync());
        Assert.Single(await dbContext.CatalogAudit
            .Where(record => record.EntityId == product.Id && record.Action == "VariantGalleryReplaced")
            .ToListAsync());
    }

    [Fact]
    public async Task InvalidGalleryUriReturns422WithoutVersionChange()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var product = await CreateProductAsync(client, "Invalid gallery");

        var response = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/images",
            product.Version,
            new
            {
                images = new[]
                {
                    new
                    {
                        id = Guid.NewGuid(),
                        assetUri = "/relative/image.jpg",
                        altText = "Invalid image",
                        displayOrder = 0,
                        contentType = "image/jpeg",
                        width = (int?)800,
                        height = (int?)800
                    }
                }
            });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ESoft.Products.Domain.IProductRepository>();
        var reloaded = await repository.GetAsync(product.Id, forUpdate: false, default);
        Assert.Equal(product.Version, reloaded!.Version);
        Assert.Empty(reloaded.Images);
    }

    [Fact]
    public async Task GalleryReplacementRetainsImmutableImageIdWhileUpdatingMetadata()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var product = await CreateProductAsync(client, "Repeated gallery");
        var imageId = Guid.Parse("97000000-0000-0000-0000-000000000001");
        var firstResponse = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/images",
            product.Version,
            new
            {
                images = new[]
                {
                    new { id = imageId, assetUri = "https://assets.example.test/old.jpg", altText = "Old", displayOrder = 0, contentType = "image/jpeg", width = (int?)800, height = (int?)800 }
                }
            });
        var first = await firstResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();
        firstResponse.EnsureSuccessStatusCode();

        var secondResponse = await SendVersionedPutAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/images",
            first!.Version,
            new
            {
                images = new[]
                {
                    new { id = imageId, assetUri = "https://assets.example.test/new.jpg", altText = "New", displayOrder = 0, contentType = "image/jpeg", width = (int?)1200, height = (int?)1200 }
                }
            });

        secondResponse.EnsureSuccessStatusCode();
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ESoft.Products.Domain.IProductRepository>();
        var reloaded = await repository.GetAsync(product.Id, forUpdate: false, default);
        var image = Assert.Single(reloaded!.Images);
        Assert.Equal(imageId, image.Id);
        Assert.Equal("New", image.AltText);
    }

    [Fact]
    public async Task SchedulingReplacementPriceClosesOpenPeriodAndAuditsOneVersion()
    {
        await using var factory = new CatalogAdminApiFactory();
        using var client = factory.CreateClient("Administrator");
        var product = await CreateProductAsync(client, "Price timeline");
        var variantResponse = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/variants",
            product.Version,
            new { sku = "PRICE-API", optionValues = new Dictionary<Guid, string>(), isDefault = true });
        var variant = await variantResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();
        variantResponse.EnsureSuccessStatusCode();
        Assert.NotNull(variant);
        var firstPriceId = Guid.Parse("96000000-0000-0000-0000-000000000001");
        var firstResponse = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/variants/{variant.Id}/prices",
            variant.Version,
            new
            {
                priceVersion = firstPriceId,
                amount = 10m,
                currency = "USD",
                effectiveFromUtc = ProductFixture.Now,
                effectiveToUtc = (DateTimeOffset?)null
            });
        var first = await firstResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();
        firstResponse.EnsureSuccessStatusCode();
        Assert.NotNull(first);

        var replacementAt = ProductFixture.Now.AddDays(1);
        var secondResponse = await SendVersionedAsync(
            client,
            $"/api/v1/admin/catalog/products/{product.Id}/variants/{variant.Id}/prices",
            first.Version,
            new
            {
                priceVersion = Guid.Parse("96000000-0000-0000-0000-000000000002"),
                amount = 11m,
                currency = "EUR",
                effectiveFromUtc = replacementAt,
                effectiveToUtc = (DateTimeOffset?)null
            });
        var second = await secondResponse.Content.ReadFromJsonAsync<CatalogMutationResponse>();

        secondResponse.EnsureSuccessStatusCode();
        Assert.Equal(first.Version + 1, second!.Version);
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ESoft.Products.Domain.IProductRepository>();
        var reloaded = await repository.GetAsync(product.Id, forUpdate: false, default);
        var prices = reloaded!.Variants.Single().Prices;
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Equal(replacementAt, prices.Single(price => price.Id == firstPriceId).EffectiveToUtc);
        Assert.Equal("EUR", reloaded.Variants.Single().EffectivePrice(replacementAt).UnitPrice.Currency.Code);
        Assert.Equal(2, await dbContext.CatalogAudit
            .CountAsync(record => record.EntityId == product.Id && record.Action == "BasePriceScheduled"));
    }

    private static async Task<CatalogMutationResponse> CreateProductAsync(HttpClient client, string name)
    {
        var key = $"test-{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)))}";
        var response = await PostCreateProductAsync(
            client,
            key,
            new { name, description = "Administrative catalog test", brandId = (Guid?)null });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CatalogMutationResponse>())!;
    }

    private static Task<HttpResponseMessage> PostCreateProductAsync(HttpClient client, string key, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/catalog/products")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        return client.SendAsync(request);
    }

    private static async Task<CatalogMutationResponse> CreateTaxonomyAsync(
        HttpClient client,
        string path,
        object body)
    {
        var response = await client.PostAsJsonAsync(path, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CatalogMutationResponse>())!;
    }

    private static object ImageBody(string id, int displayOrder) => new
    {
        id = Guid.Parse(id),
        assetUri = $"https://assets.example.test/{id}.jpg",
        altText = "Catalog image",
        displayOrder,
        contentType = "image/jpeg",
        width = 800,
        height = 800
    };

    private static async Task<HttpResponseMessage> SendVersionedAsync(
        HttpClient client,
        string path,
        long version,
        object body)
    {
        using var request = VersionedPost(path, version, body);
        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> SendVersionedPutAsync(
        HttpClient client,
        string path,
        long version,
        object body)
    {
        using var request = VersionedRequest(HttpMethod.Put, path, version, body);
        return await client.SendAsync(request);
    }

    private static HttpRequestMessage VersionedPost(string path, long version, object body)
        => VersionedRequest(HttpMethod.Post, path, version, body);

    private static HttpRequestMessage VersionedRequest(HttpMethod method, string path, long version, object body)
    {
        var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        return request;
    }

    private sealed record CatalogMutationResponse(Guid Id, long Version);
}

internal sealed class CatalogAdminApiFactory : WebApplicationFactory<Program>
{
    public const string ActorId = "50000000-0000-0000-0000-000000000001";
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly TelemetryScopeLoggerProvider _telemetry = new();

    public IReadOnlyCollection<string> TelemetryCorrelationIds => _telemetry.CorrelationIds;

    public CatalogAdminApiFactory() => _connection.Open();

    public HttpClient CreateClient(string role)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.RoleHeader, role);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production").ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddProvider(_telemetry);
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
            services.RemoveAll<DbContextOptions<ProductsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ProductsDbContext>>();
            services.RemoveAll<ProductsDbContext>();
            services.AddDbContext<ProductsDbContext>(options => options.UseSqlite(_connection));
            services.RemoveAll<IProductRepository>();
            services.AddScoped<EfProductRepository>();
            services.AddScoped<IProductRepository>(provider =>
                new RaceProductRepository(provider.GetRequiredService<EfProductRepository>()));
            services.RemoveAll<ICatalogIntegrationEventPublisher>();
            services.AddSingleton<RecordingCatalogPublisher>();
            services.AddSingleton<ICatalogIntegrationEventPublisher>(provider =>
                provider.GetRequiredService<RecordingCatalogPublisher>());
            services.AddAuthentication(TestAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName,
                    _ => { });

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<ProductsDbContext>().Database.EnsureCreated();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}

internal sealed class TelemetryScopeLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _correlationIds = new();
    private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

    public IReadOnlyCollection<string> CorrelationIds => _correlationIds.ToArray();

    public ILogger CreateLogger(string categoryName) => new ScopeLogger(categoryName, this);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

    public void Dispose() { }

    private sealed class ScopeLogger(string categoryName, TelemetryScopeLoggerProvider owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) =>
            categoryName == "Esoft.Core.Api.RequestTelemetryMiddleware" && logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            owner._scopes.ForEachScope((scope, provider) =>
            {
                if (scope is IEnumerable<KeyValuePair<string, object?>> values)
                {
                    var correlation = values.FirstOrDefault(value => value.Key == "CorrelationId").Value?.ToString();
                    if (!string.IsNullOrWhiteSpace(correlation))
                        provider._correlationIds.Enqueue(correlation);
                }
            }, owner);
        }
    }
}

internal sealed class RaceProductRepository(EfProductRepository inner) : IProductRepository
{
    public const string RaceSku = "RACE-DB-UNIQUE";

    public Task<Product?> GetAsync(Guid id, bool forUpdate, CancellationToken cancellationToken) =>
        inner.GetAsync(id, forUpdate, cancellationToken);

    public Task AddAsync(Product product, CancellationToken cancellationToken) =>
        inner.AddAsync(product, cancellationToken);

    public Task<bool> SkuExistsAsync(
        string normalizedSku,
        Guid? excludingVariantId,
        CancellationToken cancellationToken) =>
        string.Equals(normalizedSku, RaceSku, StringComparison.Ordinal)
            ? Task.FromResult(false)
            : inner.SkuExistsAsync(normalizedSku, excludingVariantId, cancellationToken);
}

internal sealed class RecordingCatalogPublisher : ICatalogIntegrationEventPublisher
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<Guid> _correlationIds = new();
    public IReadOnlyCollection<Guid> CorrelationIds => _correlationIds.ToArray();

    public Task ProductChangedAsync(Product product, Guid correlationId, CancellationToken cancellationToken)
    {
        _correlationIds.Enqueue(correlationId);
        return Task.CompletedTask;
    }

    public Task LifecycleChangedAsync(Product product, Guid correlationId, CancellationToken cancellationToken)
    {
        _correlationIds.Enqueue(correlationId);
        return Task.CompletedTask;
    }

    public Task VariantChangedAsync(
        Product product,
        ProductVariant variant,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        _correlationIds.Enqueue(correlationId);
        return Task.CompletedTask;
    }

    public Task BasePriceChangedAsync(
        Product product,
        ProductVariant variant,
        CatalogPrice price,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        _correlationIds.Enqueue(correlationId);
        return Task.CompletedTask;
    }
}

internal sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "CatalogAdminTests";
    public const string RoleHeader = "X-Test-Role";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(RoleHeader, out var role))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new[]
        {
            new Claim("sub", CatalogAdminApiFactory.ActorId),
            new Claim("iss", "https://issuer.example.test"),
            new Claim(EsoftClaims.Role, role.ToString())
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            claims,
            SchemeName,
            nameType: "name",
            roleType: EsoftClaims.Role));
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(principal, SchemeName)));
    }
}
