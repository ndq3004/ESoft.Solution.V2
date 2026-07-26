namespace ESoft.Products.API.Contracts.V1;

public sealed record ProductResponse(Guid Id, string Sku, string Name, string Description, string Category, string Brand, decimal Price, string Currency, decimal Rating, bool IsActive, bool InStock);
public sealed record ProductCollectionResponse(IReadOnlyCollection<ProductResponse> Items, int Total);
public sealed record ProductQuoteResponse(Guid ProductId, Guid VariantId, string Sku, string DisplayName,
    decimal UnitPrice, string Currency, Guid PriceVersion, DateTimeOffset CalculatedAtUtc);
