using ESoft.Commerce.Primitives;
using ESoft.Products.Domain;

namespace ESoft.Products.Infrastructure;

public sealed class InMemoryProductRepository : IProductRepository
{
    private static readonly Product[] Products =
    [
        New("6e19c91b-b5d6-4940-a3b9-a3bd25d370c1", "16b7cb66-7c82-4e0d-aeb4-a1b26a968901", "AIR-KNIT-001", "Air Knit Runner", "Breathable everyday trainers with responsive cushioning.", "Footwear", 89m, 4.8m),
        New("f3941d9f-6d1a-424b-b587-d5f7271cc1ba", "b78f45ef-9eb6-4af2-a49f-01d3b3ae746d", "CITY-PACK-001", "City Daypack", "A compact, weather-ready pack for work and weekends.", "Bags", 64m, 4.7m),
        New("11e7b71e-4b7b-4ce4-b678-9ddf38f3d03f", "f9181b74-8680-4b5e-bac9-dc0918625f4f", "STUDIO-001", "Studio Wireless", "Balanced sound and all-day comfort without cables.", "Audio", 129m, 4.9m),
        New("fd916f11-f522-4bb0-a7dd-4cc540c077ba", "47726f94-65ec-41c2-9e27-d57a59b65d42", "TRAIL-001", "Trail Flask", "Double-wall steel keeps drinks cold for up to 24 hours.", "Outdoors", 32m, 4.6m),
        New("e541494f-109f-48a6-9fa3-e0fe03631f1d", "8d8e1d9a-8e3d-4c91-bc76-7a5711a7f81f", "LAMP-001", "Soft Glow Lamp", "A warm, dimmable light designed for calm evenings.", "Home", 48m, 4.5m),
        New("1741d2e2-bd14-48c8-9ca2-a61a84a050d5", "aadcae5e-7dc7-4827-a7ed-0bb47a67a134", "WATCH-001", "Daily Watch", "A clean, durable timepiece for every kind of day.", "Accessories", 110m, 4.8m)
    ];

    public Task<IReadOnlyCollection<Product>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Product>>(Products);
    public Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Products.SingleOrDefault(product => product.Id == id));

    private static Product New(string id, string variantId, string sku, string name, string description,
        string category, decimal price, decimal rating) =>
        new(Guid.Parse(id), name, description, category, "ESoft", rating, true,
        [
            new ProductVariant(Guid.Parse(variantId), new Sku(sku), true, true,
                [new CatalogPrice(Guid.Parse(variantId), new Money(price, new Currency("USD")), DateTimeOffset.UnixEpoch)])
        ]);
}
