using ESoft.Products.Domain;
using ESoft.Products.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ESoft.Feature1.Tests;

public sealed class CatalogPersistenceTests
{
    [Fact]
    public async Task ProductGraphSurvivesNewDbContext()
    {
        await using var database = await CatalogDatabase.CreateAsync();
        var color = ProductFixture.OptionDefinition("Color");
        var category = ProductFixture.Category("Apparel");
        var red = ProductFixture.Variant(
            "GRAPH-RED",
            [("Color", "Red")],
            [ProductFixture.Image(Guid.Parse("81000000-0000-0000-0000-000000000001"), 0)]);
        var blue = ProductFixture.Variant("GRAPH-BLUE", ("Color", "Blue"));
        var product = ProductFixture.CatalogProduct(
            brand: ProductFixture.Brand("Contoso"),
            categories: [category],
            primaryCategoryId: category.Id,
            optionDefinitions: [color],
            variants: [red, blue],
            defaultVariantId: blue.Id,
            images: [ProductFixture.Image(Guid.Parse("81000000-0000-0000-0000-000000000002"), 0)]);

        await using (var write = database.NewContext())
        {
            await new EfProductRepository(write).AddAsync(product, default);
            await new EfCatalogUnitOfWork(write).SaveChangesAsync(default);
        }

        await using var read = database.NewContext();
        var reloaded = await new EfProductRepository(read).GetAsync(product.Id, forUpdate: false, default);

        Assert.NotNull(reloaded);
        Assert.Equal("Contoso", reloaded.Brand);
        Assert.Equal([category.Id], reloaded.Categories.Select(item => item.Id));
        Assert.Equal([color.Id], reloaded.OptionDefinitions.Select(item => item.Id));
        Assert.Equal(["GRAPH-BLUE", "GRAPH-RED"], reloaded.Variants.Select(item => item.Sku.Value).Order());
        Assert.Equal("GRAPH-BLUE", reloaded.DefaultVariant.Sku.Value);
        Assert.Single(reloaded.Images);
        Assert.Single(reloaded.Variants.Single(item => item.Sku.Value == "GRAPH-RED").Images);
        Assert.Equal(10m, reloaded.DefaultVariant.Prices.Single().UnitPrice.Amount);
        Assert.Equal("USD", reloaded.DefaultVariant.Prices.Single().UnitPrice.Currency.Code);
    }

    [Fact]
    public async Task NormalizedSkuIsGloballyUnique()
    {
        await using var database = await CatalogDatabase.CreateAsync();
        await using var db = database.NewContext();
        var first = ProductWith("global-sku", Guid.Parse("82000000-0000-0000-0000-000000000001"));
        var second = ProductWith("GLOBAL-SKU", Guid.Parse("82000000-0000-0000-0000-000000000002"));
        db.Products.AddRange(first, second);

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task StaleProductVersionThrowsDbUpdateConcurrencyException()
    {
        await using var database = await CatalogDatabase.CreateAsync();
        var product = ProductWith("CONCURRENCY-SKU", Guid.Parse("83000000-0000-0000-0000-000000000001"));
        await using (var seed = database.NewContext())
        {
            seed.Products.Add(product);
            await seed.SaveChangesAsync();
        }

        await using var first = database.NewContext();
        await using var second = database.NewContext();
        var firstCopy = await new EfProductRepository(first).GetAsync(product.Id, forUpdate: true, default);
        var staleCopy = await new EfProductRepository(second).GetAsync(product.Id, forUpdate: true, default);
        firstCopy!.Publish(ProductFixture.Now);
        staleCopy!.Publish(ProductFixture.Now.AddMinutes(1));
        await first.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public async Task BrandNameIsUniqueCaseInsensitively()
    {
        await using var database = await CatalogDatabase.CreateAsync();
        await using var db = database.NewContext();
        db.Brands.AddRange(
            new Brand(Guid.Parse("84000000-0000-0000-0000-000000000001"), "Contoso", true),
            new Brand(Guid.Parse("84000000-0000-0000-0000-000000000002"), " contoso ", true));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task UnitOfWorkDoesNotTranslateUnrelatedUniqueConstraintFailure()
    {
        await using var database = await CatalogDatabase.CreateAsync();
        await using var db = database.NewContext();
        db.Brands.AddRange(
            new Brand(Guid.NewGuid(), "Unrelated unique", true),
            new Brand(Guid.NewGuid(), " unrelated unique ", true));

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new EfCatalogUnitOfWork(db).SaveChangesAsync(default));
    }

    [Fact]
    public async Task CategoryNameIsUniqueWithinParent()
    {
        await using var database = await CatalogDatabase.CreateAsync();
        await using var db = database.NewContext();
        var parentId = Guid.Parse("85000000-0000-0000-0000-000000000001");
        db.Categories.AddRange(
            new Category(parentId, "Clothing", null, true, 0),
            new Category(Guid.Parse("85000000-0000-0000-0000-000000000002"), "Shoes", parentId, true, 0),
            new Category(Guid.Parse("85000000-0000-0000-0000-000000000003"), " shoes ", parentId, true, 1));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task SeederIsIdempotentAndCreatesExplicitDefaultVariants()
    {
        await using var database = await CatalogDatabase.CreateAsync();
        await using (var first = database.NewContext())
            await new CatalogSeeder(first).SeedAsync(default);
        await using (var second = database.NewContext())
            await new CatalogSeeder(second).SeedAsync(default);

        await using var verify = database.NewContext();
        var products = await verify.Products.Include("_variants").ToListAsync();

        Assert.Equal(6, products.Count);
        Assert.All(products, product =>
        {
            Assert.Single(product.Variants);
            Assert.Equal(product.Variants.Single().Id, product.DefaultVariantId);
        });
    }

    [Fact]
    public void SqlServerModelUsesBoundedUniqueOptionFingerprint()
    {
        using var context = new ProductsDbContext(
            new DbContextOptionsBuilder<ProductsDbContext>()
                .UseSqlServer("Server=unused;Database=unused;User Id=unused;Password=unused")
                .Options);

        var variant = context.Model.FindEntityType(typeof(ProductVariant));
        var fingerprint = variant!.FindProperty(nameof(ProductVariant.OptionCombinationFingerprint));
        var index = variant.GetIndexes().Single(candidate =>
            candidate.Properties.Select(property => property.Name).SequenceEqual(
                ["ProductId", nameof(ProductVariant.OptionCombinationFingerprint)]));

        Assert.Equal(64, fingerprint!.GetMaxLength());
        Assert.Equal("varchar(64)", fingerprint.GetColumnType());
        Assert.True(index.IsUnique);
    }

    [Fact]
    public async Task ProductAttributesSurviveNewDbContext()
    {
        await using var database = await CatalogDatabase.CreateAsync();
        var product = ProductWith("ATTRIBUTE-SKU", Guid.Parse("94000000-0000-0000-0000-000000000001"));
        var category = product.Categories.Single();
        product.ReplaceDetails(
            product.Name,
            product.Description,
            ProductFixture.Brand("Attribute brand"),
            [category],
            category.Id,
            [new ProductAttribute(" material ", " Cotton "), new ProductAttribute("Fit", "Regular")],
            ProductFixture.Now);

        await using (var write = database.NewContext())
        {
            write.Products.Add(product);
            await write.SaveChangesAsync();
        }

        await using var read = database.NewContext();
        var reloaded = await new EfProductRepository(read).GetAsync(product.Id, forUpdate: false, default);

        Assert.NotNull(reloaded);
        Assert.Equal(["FIT", "MATERIAL"], reloaded.Attributes.Select(attribute => attribute.NormalizedKey).Order());
        Assert.Equal("Cotton", reloaded.Attributes.Single(attribute => attribute.NormalizedKey == "MATERIAL").Value);
    }

    [Fact]
    public void ProductAttributeModelHasUniqueNormalizedKeyPerProduct()
    {
        using var context = new ProductsDbContext(
            new DbContextOptionsBuilder<ProductsDbContext>()
                .UseSqlServer("Server=unused;Database=unused;User Id=unused;Password=unused")
                .Options);

        var attribute = context.Model.FindEntityType(typeof(ProductAttribute));
        var index = attribute!.GetIndexes().Single(candidate =>
            candidate.Properties.Select(property => property.Name).SequenceEqual(
                ["ProductId", nameof(ProductAttribute.NormalizedKey)]));

        Assert.True(index.IsUnique);
        Assert.Equal(100, attribute.FindProperty(nameof(ProductAttribute.NormalizedKey))!.GetMaxLength());
    }

    private static Product ProductWith(string sku, Guid productId)
    {
        var variant = new ProductVariant(
            Guid.NewGuid(),
            new Sku(sku),
            true,
            true,
            [new CatalogPrice(Guid.NewGuid(), ProductFixture.Usd(10m), ProductFixture.Now.AddDays(-1))]);
        var brand = new Brand(Guid.NewGuid(), $"Brand-{productId:N}", true);
        var category = new Category(Guid.NewGuid(), $"Category-{productId:N}", null, true, 0);
        return new Product(
            productId,
            "Persistence product",
            "Persistence description",
            0m,
            true,
            brand,
            [category],
            category.Id,
            [],
            [variant],
            variant.Id,
            [ProductFixture.Image(Guid.NewGuid(), 0)]);
    }

    private sealed class CatalogDatabase(SqliteConnection connection) : IAsyncDisposable
    {
        public static async Task<CatalogDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var database = new CatalogDatabase(connection);
            await using var context = database.NewContext();
            await context.Database.EnsureCreatedAsync();
            return database;
        }

        public ProductsDbContext NewContext() => new(
            new DbContextOptionsBuilder<ProductsDbContext>()
                .UseSqlite(connection)
                .EnableDetailedErrors()
                .Options);

        public ValueTask DisposeAsync() => connection.DisposeAsync();
    }
}
