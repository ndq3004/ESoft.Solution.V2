using ESoft.Products.Domain;
using ESoft.Products.Application.Products;
using ESoft.Products.Infrastructure.Availability;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Products.Infrastructure.Persistence;

public sealed class EfProductRepository(ProductsDbContext dbContext)
    : IProductRepository, ILegacyProductQueryRepository, IPublicProductQueryRepository
{
    public Task<Product?> GetAsync(Guid id, bool forUpdate, CancellationToken cancellationToken) =>
        ProductGraph(forUpdate).SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task AddAsync(Product product, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        dbContext.Products.Add(product);
        return Task.CompletedTask;
    }

    public Task<bool> SkuExistsAsync(
        string normalizedSku,
        Guid? excludingVariantId,
        CancellationToken cancellationToken) =>
        dbContext.Variants.AnyAsync(
            variant => variant.Id != excludingVariantId && variant.Sku == new Sku(normalizedSku),
            cancellationToken);

    public async Task<IReadOnlyCollection<Product>> ListAsync(CancellationToken cancellationToken = default) =>
        await ProductGraph(forUpdate: false).ToListAsync(cancellationToken);

    public Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync(id, forUpdate: false, cancellationToken);

    public async Task<PagedResult<Product>> ListPublishedAsync(
        int page,
        int pageSize,
        Guid? categoryId,
        Guid? brandId,
        CancellationToken cancellationToken)
    {
        IQueryable<Product> filtered = dbContext.Products
            .Where(product => product.Lifecycle == ProductLifecycle.Published);
        if (categoryId is { } selectedCategoryId)
        {
            var memberships = dbContext.Set<Dictionary<string, object>>("ProductCategories");
            filtered = filtered.Where(product => memberships.Any(membership =>
                EF.Property<Guid>(membership, "ProductId") == product.Id &&
                EF.Property<Guid>(membership, "CategoryId") == selectedCategoryId));
        }
        if (brandId is { } selectedBrandId)
            filtered = filtered.Where(product => product.BrandId == selectedBrandId);

        var total = await filtered.CountAsync(cancellationToken);
        var skip = Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        var pageQuery = filtered
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Id)
            .Skip((int)skip)
            .Take(pageSize);
        var items = await ProductGraph(pageQuery, forUpdate: false).ToListAsync(cancellationToken);
        return new(items, page, pageSize, total);
    }

    public Task<Product?> FindPublishedAsync(Guid id, CancellationToken cancellationToken) =>
        ProductGraph(forUpdate: false).SingleOrDefaultAsync(
            product => product.Id == id && product.Lifecycle == ProductLifecycle.Published,
            cancellationToken);

    public async Task<IReadOnlyCollection<Product>> FindPublishedByVariantIdsAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken)
    {
        if (variantIds.Count == 0) return [];
        var productIds = await dbContext.Variants.AsNoTracking()
            .Where(variant => variantIds.Contains(variant.Id))
            .Select(variant => EF.Property<Guid>(variant, "ProductId"))
            .Distinct()
            .ToArrayAsync(cancellationToken);
        return await ProductGraph(forUpdate: false)
            .Where(product => product.Lifecycle == ProductLifecycle.Published && productIds.Contains(product.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, PublicVariantAvailability>> GetAvailabilityAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken)
    {
        if (variantIds.Count == 0)
            return new Dictionary<Guid, PublicVariantAvailability>();

        return await dbContext.VariantAvailability
            .AsNoTracking()
            .Where(projection => variantIds.Contains(projection.VariantId))
            .Select(projection => new PublicVariantAvailability(
                projection.VariantId,
                projection.Availability,
                projection.OccurredAtUtc))
            .ToDictionaryAsync(projection => projection.VariantId, cancellationToken);
    }

    private IQueryable<Product> ProductGraph(bool forUpdate)
    {
        return ProductGraph(dbContext.Products, forUpdate);
    }

    private static IQueryable<Product> ProductGraph(IQueryable<Product> products, bool forUpdate)
    {
        IQueryable<Product> query = products
            .Include("_brand")
            .Include("_categories")
            .Include("_optionDefinitions")
            .Include("_images")
            .Include("_attributes")
            .Include("_variants._optionValues")
            .Include("_variants._prices")
            .Include("_variants._images")
            .AsSplitQuery();
        return forUpdate ? query : query.AsNoTracking();
    }
}
