using System.ComponentModel.DataAnnotations;

namespace ESoft.Search.API.Contracts.V2;

public sealed class SearchProductsRequest
{
    public string? Query { get; init; }
    public string[]? Category { get; init; }
    public string[]? Brand { get; init; }
    public decimal? MinimumPrice { get; init; }
    public decimal? MaximumPrice { get; init; }
    [Range(0, 5)] public decimal? MinimumRating { get; init; }
    public bool? InStock { get; init; }
    public string? Sort { get; init; }
    [Range(1, int.MaxValue)] public int? Page { get; init; }
    [Range(1, 100)] public int? PageSize { get; init; }
    public Dictionary<string, string[]>? Attributes { get; init; }
}

public sealed record SearchProductItemResponse(
    Guid ProductId,
    string Name,
    string Description,
    string Category,
    string Brand,
    decimal Price,
    decimal Rating,
    bool InStock);

public sealed record SearchProductsResponse(
    IReadOnlyCollection<SearchProductItemResponse> Items,
    long Total,
    int Page,
    int PageSize);
