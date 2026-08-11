namespace ESoft.Products.API.Contracts.Internal;

public sealed record SearchRebuildProductResponse(
    Guid ProductId,
    long SourceVersion,
    DateTimeOffset PublishedAtUtc);

public sealed record SearchRebuildPageResponse(
    IReadOnlyCollection<SearchRebuildProductResponse> Items,
    int Page,
    int PageSize,
    int Total);
