using ESoft.Products.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Products.Infrastructure.Persistence;

public sealed class EfCatalogTaxonomyRepository(ProductsDbContext dbContext) : ICatalogTaxonomyRepository
{
    public Task<Brand?> GetBrandAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Brands.SingleOrDefaultAsync(brand => brand.Id == id, cancellationToken);

    public Task<Category?> GetCategoryAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Categories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);

    public Task AddBrandAsync(Brand brand, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        dbContext.Brands.Add(brand);
        return Task.CompletedTask;
    }

    public Task AddCategoryAsync(Category category, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        dbContext.Categories.Add(category);
        return Task.CompletedTask;
    }
}
