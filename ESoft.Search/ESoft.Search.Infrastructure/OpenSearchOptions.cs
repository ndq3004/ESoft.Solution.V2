namespace ESoft.Search.Infrastructure;

public sealed class OpenSearchOptions
{
    public const string SectionName = "OpenSearch";
    public string BaseUrl { get; init; } = "http://localhost:9200";
    public string IndexName { get; init; } = "products-v2";
}
