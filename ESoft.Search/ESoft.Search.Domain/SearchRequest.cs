namespace ESoft.Search.Domain;

/// <summary>
/// Public-search query expressed independently from any search-engine syntax.
/// </summary>
public sealed record SearchRequest
{
    public const int DefaultPageSize = 24;
    public const int MaximumPageSize = 100;

    public SearchRequest(
        string? query,
        IEnumerable<string>? categories,
        IEnumerable<string>? brands,
        decimal? minimumPrice,
        decimal? maximumPrice,
        decimal? minimumRating,
        IReadOnlyDictionary<string, IReadOnlyCollection<string>>? attributes,
        bool? inStock,
        ProductSort sort,
        int page = 1,
        int pageSize = DefaultPageSize)
    {
        if (minimumPrice is < 0)
            throw new ArgumentOutOfRangeException(nameof(minimumPrice));
        if (maximumPrice is < 0)
            throw new ArgumentOutOfRangeException(nameof(maximumPrice));
        if (minimumPrice is not null && maximumPrice is not null && minimumPrice > maximumPrice)
            throw new ArgumentException("Minimum price cannot exceed maximum price.", nameof(minimumPrice));
        if (minimumRating is < 0 or > 5)
            throw new ArgumentOutOfRangeException(nameof(minimumRating));

        Query = NormalizeOptional(query);
        Categories = NormalizeValues(categories);
        Brands = NormalizeValues(brands);
        MinimumPrice = minimumPrice;
        MaximumPrice = maximumPrice;
        MinimumRating = minimumRating;
        Attributes = NormalizeAttributes(attributes);
        InStock = inStock;
        Sort = sort;
        Page = Math.Max(1, page);
        PageSize = Math.Clamp(pageSize, 1, MaximumPageSize);
    }

    public string? Query { get; }
    public IReadOnlyCollection<string> Categories { get; }
    public IReadOnlyCollection<string> Brands { get; }
    public decimal? MinimumPrice { get; }
    public decimal? MaximumPrice { get; }
    public decimal? MinimumRating { get; }
    public IReadOnlyDictionary<string, IReadOnlyCollection<string>> Attributes { get; }
    public bool? InStock { get; }
    public ProductSort Sort { get; }
    public int Page { get; }
    public int PageSize { get; }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static IReadOnlyCollection<string> NormalizeValues(IEnumerable<string>? values) =>
        (values ?? [])
            .Select(NormalizeOptional)
            .Where(value => value is not null)
            .Select(value => value!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static IReadOnlyDictionary<string, IReadOnlyCollection<string>> NormalizeAttributes(
        IReadOnlyDictionary<string, IReadOnlyCollection<string>>? attributes)
    {
        var normalized = new SortedDictionary<string, IReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase);
        if (attributes is null)
            return normalized;

        foreach (var (key, values) in attributes)
        {
            var normalizedKey = NormalizeOptional(key)?.ToLowerInvariant();
            var normalizedValues = NormalizeValues(values)
                .Select(value => value.ToLowerInvariant())
                .ToArray();
            if (normalizedKey is not null && normalizedValues.Length > 0)
                normalized[normalizedKey] = normalizedValues;
        }

        return normalized;
    }
}
