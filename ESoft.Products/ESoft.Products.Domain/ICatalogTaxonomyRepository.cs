namespace ESoft.Products.Domain;

public interface ICatalogTaxonomyRepository
{
    Task<Brand?> GetBrandAsync(Guid id, CancellationToken cancellationToken);
    Task<Category?> GetCategoryAsync(Guid id, CancellationToken cancellationToken);
    Task AddBrandAsync(Brand brand, CancellationToken cancellationToken);
    Task AddCategoryAsync(Category category, CancellationToken cancellationToken);
}
