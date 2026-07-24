using System.ComponentModel.DataAnnotations;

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
    [property: Required, StringLength(200)] string Name,
    [property: Required, StringLength(2000)] string Description,
    [property: Required, StringLength(100)] string Category,
    [property: Required, StringLength(100)] string Brand,
    [property: Range(0.01, double.MaxValue)] decimal Price,
    [property: Range(0, 5)] decimal Rating,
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
