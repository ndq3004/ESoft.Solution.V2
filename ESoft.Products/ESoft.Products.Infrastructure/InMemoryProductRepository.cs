using ESoft.Products.Domain;

namespace ESoft.Products.Infrastructure;

public sealed class InMemoryProductRepository : IProductRepository
{
    private static readonly Product[] Products =
    [
        New("6e19c91b-b5d6-4940-a3b9-a3bd25d370c1", "AIR-KNIT-001", "Air Knit Runner", "Breathable everyday trainers with responsive cushioning.", "Footwear", "ESoft", 89m, 4.8m),
        New("f3941d9f-6d1a-424b-b587-d5f7271cc1ba", "CITY-PACK-001", "City Daypack", "A compact, weather-ready pack for work and weekends.", "Bags", "ESoft", 64m, 4.7m),
        New("11e7b71e-4b7b-4ce4-b678-9ddf38f3d03f", "STUDIO-001", "Studio Wireless", "Balanced sound and all-day comfort without cables.", "Audio", "ESoft", 129m, 4.9m),
        New("fd916f11-f522-4bb0-a7dd-4cc540c077ba", "TRAIL-001", "Trail Flask", "Double-wall steel keeps drinks cold for up to 24 hours.", "Outdoors", "ESoft", 32m, 4.6m),
        New("e541494f-109f-48a6-9fa3-e0fe03631f1d", "LAMP-001", "Soft Glow Lamp", "A warm, dimmable light designed for calm evenings.", "Home", "ESoft", 48m, 4.5m),
        New("1741d2e2-bd14-48c8-9ca2-a61a84a050d5", "WATCH-001", "Daily Watch", "A clean, durable timepiece for every kind of day.", "Accessories", "ESoft", 110m, 4.8m)
    ];

    public Task<IReadOnlyCollection<Product>> ListAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyCollection<Product>>(Products);
    public Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Products.SingleOrDefault(product => product.Id == id));
    private static Product New(string id, string sku, string name, string description, string category, string brand, decimal price, decimal rating) => new(Guid.Parse(id), sku, name, description, category, brand, price, "USD", rating, true, true);
}
