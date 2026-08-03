using ESoft.Commerce.Primitives;
using ESoft.Products.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Products.Infrastructure.Persistence;

public sealed class CatalogSeeder(ProductsDbContext dbContext)
{
    private static readonly Guid BrandId = Guid.Parse("bc6275b1-2cc6-47c3-84f0-cf9752de7180");

    private static readonly SeedProduct[] Samples =
    [
        new("6e19c91b-b5d6-4940-a3b9-a3bd25d370c1", "16b7cb66-7c82-4e0d-aeb4-a1b26a968901", "AIR-KNIT-001", "Air Knit Runner", "Breathable everyday trainers with responsive cushioning.", "Footwear", "8d1a763a-1b71-46e0-aae0-b8e937691bc1", 89m, 4.8m),
        new("f3941d9f-6d1a-424b-b587-d5f7271cc1ba", "b78f45ef-9eb6-4af2-a49f-01d3b3ae746d", "CITY-PACK-001", "City Daypack", "A compact, weather-ready pack for work and weekends.", "Bags", "8d1a763a-1b71-46e0-aae0-b8e937691bc2", 64m, 4.7m),
        new("11e7b71e-4b7b-4ce4-b678-9ddf38f3d03f", "f9181b74-8680-4b5e-bac9-dc0918625f4f", "STUDIO-001", "Studio Wireless", "Balanced sound and all-day comfort without cables.", "Audio", "8d1a763a-1b71-46e0-aae0-b8e937691bc3", 129m, 4.9m),
        new("fd916f11-f522-4bb0-a7dd-4cc540c077ba", "47726f94-65ec-41c2-9e27-d57a59b65d42", "TRAIL-001", "Trail Flask", "Double-wall steel keeps drinks cold for up to 24 hours.", "Outdoors", "8d1a763a-1b71-46e0-aae0-b8e937691bc4", 32m, 4.6m),
        new("e541494f-109f-48a6-9fa3-e0fe03631f1d", "8d8e1d9a-8e3d-4c91-bc76-7a5711a7f81f", "LAMP-001", "Soft Glow Lamp", "A warm, dimmable light designed for calm evenings.", "Home", "8d1a763a-1b71-46e0-aae0-b8e937691bc5", 48m, 4.5m),
        new("1741d2e2-bd14-48c8-9ca2-a61a84a050d5", "aadcae5e-7dc7-4827-a7ed-0bb47a67a134", "WATCH-001", "Daily Watch", "A clean, durable timepiece for every kind of day.", "Accessories", "8d1a763a-1b71-46e0-aae0-b8e937691bc6", 110m, 4.8m)
    ];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var brand = await dbContext.Brands.SingleOrDefaultAsync(item => item.Id == BrandId, cancellationToken);
        if (brand is null)
        {
            brand = new Brand(BrandId, "ESoft", true);
            dbContext.Brands.Add(brand);
        }

        var categoryIds = Samples.Select(sample => sample.CategoryId).ToArray();
        var categories = await dbContext.Categories
            .Where(category => categoryIds.Contains(category.Id))
            .ToDictionaryAsync(category => category.Id, cancellationToken);
        foreach (var sample in Samples.Where(sample => !categories.ContainsKey(sample.CategoryId)))
        {
            var category = new Category(sample.CategoryId, sample.CategoryName, null, true, 0);
            categories.Add(category.Id, category);
            dbContext.Categories.Add(category);
        }
        await dbContext.SaveChangesAsync(cancellationToken);

        var productIds = Samples.Select(sample => sample.ProductId).ToArray();
        var existingIds = await dbContext.Products
            .Where(product => productIds.Contains(product.Id))
            .Select(product => product.Id)
            .ToListAsync(cancellationToken);
        foreach (var sample in Samples.Where(sample => !existingIds.Contains(sample.ProductId)))
        {
            var variant = new ProductVariant(
                sample.VariantId,
                new Sku(sample.Sku),
                true,
                true,
                [new CatalogPrice(sample.VariantId, new Money(sample.Price, "USD"), DateTimeOffset.UnixEpoch)]);
            var product = new Product(
                sample.ProductId,
                sample.Name,
                sample.Description,
                sample.Rating,
                true,
                brand,
                [categories[sample.CategoryId]],
                sample.CategoryId,
                [],
                [variant],
                variant.Id,
                [new CatalogImage(
                    sample.ProductId,
                    $"https://assets.example.test/catalog/{sample.ProductId:N}.jpg",
                    sample.Name,
                    0)]);
            product.Publish(DateTimeOffset.UnixEpoch);
            dbContext.Products.Add(product);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private sealed record SeedProduct(
        string Product,
        string Variant,
        string Sku,
        string Name,
        string Description,
        string CategoryName,
        string CategoryIdentifier,
        decimal Price,
        decimal Rating)
    {
        public Guid ProductId { get; } = Guid.Parse(Product);
        public Guid VariantId { get; } = Guid.Parse(Variant);
        public Guid CategoryId { get; } = Guid.Parse(CategoryIdentifier);
    }
}
