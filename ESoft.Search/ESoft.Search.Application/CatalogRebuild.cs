using ESoft.Search.Domain;

namespace ESoft.Search.Application;

public sealed record CatalogRebuildItem(Guid ProductId, long SourceVersion, DateTimeOffset PublishedAtUtc);
public sealed record CatalogRebuildPage(IReadOnlyCollection<CatalogRebuildItem> Items, int Page, int PageSize, int Total);

public interface ICatalogRebuildSource
{
    Task<CatalogRebuildPage> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<SearchProduct?> GetProductAsync(Guid productId, long sourceVersion, DateTimeOffset publishedAtUtc, CancellationToken cancellationToken = default);
}

public sealed class CatalogRebuildService(ICatalogRebuildSource source, IProductSearchIndex index)
{
    public async Task<int> RebuildAsync(CancellationToken cancellationToken = default)
    {
        var page = 1;
        var indexed = 0;
        while (true)
        {
            var batch = await source.GetPageAsync(page, 100, cancellationToken);
            foreach (var item in batch.Items)
            {
                var product = await source.GetProductAsync(item.ProductId, item.SourceVersion, item.PublishedAtUtc, cancellationToken);
                if (product is not null)
                {
                    await index.UpsertIfNewerAsync(product, cancellationToken);
                    indexed++;
                }
            }
            if (page * batch.PageSize >= batch.Total) return indexed;
            page++;
        }
    }
}
