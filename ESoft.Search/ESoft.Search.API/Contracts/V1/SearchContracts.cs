namespace ESoft.Search.API.Contracts.V1;

public sealed record ProductSearchRequest(
    string? Query,
    string? Category,
    string? Brand,
    decimal? MinimumPrice,
    decimal? MaximumPrice,
    bool? InStock,
    string? Sort);

public sealed record IndexProductRequest(
    string Name,
    string Description,
    string Category,
    string Brand,
    decimal Price,
    decimal Rating,
    bool InStock);

public sealed record SearchProductResponse(
    Guid ProductId,
    string Name,
    string Description,
    string Category,
    string Brand,
    decimal Price,
    decimal Rating,
    bool InStock);

public sealed record ProductSearchResponse(
    IReadOnlyCollection<SearchProductResponse> Items,
    int Total);
