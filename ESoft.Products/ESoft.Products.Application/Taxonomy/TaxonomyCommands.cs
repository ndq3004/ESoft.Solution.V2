using ESoft.Products.Domain;

namespace ESoft.Products.Application.Taxonomy;

public sealed record CreateBrandCommand(string DisplayName, bool IsActive);

public sealed record CreateCategoryCommand(string DisplayName, Guid? ParentId, bool IsActive, int SortOrder);

public sealed class TaxonomyCommandHandlers(
    ICatalogTaxonomyRepository taxonomy,
    ICatalogAuditWriter audit,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<Guid> HandleAsync(
        CreateBrandCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var brand = new Brand(Guid.NewGuid(), command.DisplayName, command.IsActive);
        await taxonomy.AddBrandAsync(brand, cancellationToken);
        await audit.AppendAsync(new CatalogAuditEntry(
            "Brand",
            brand.Id,
            "BrandCreated",
            actorId,
            correlationId,
            0,
            0,
            timeProvider.GetUtcNow(),
            new Dictionary<string, object?> { ["displayName"] = brand.DisplayName }), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return brand.Id;
    }

    public async Task<Guid> HandleAsync(
        CreateCategoryCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        if (command.ParentId is { } parentId &&
            await taxonomy.GetCategoryAsync(parentId, cancellationToken) is null)
            throw new KeyNotFoundException($"Category '{parentId}' was not found.");

        var category = new Category(
            Guid.NewGuid(),
            command.DisplayName,
            command.ParentId,
            command.IsActive,
            command.SortOrder);
        await taxonomy.AddCategoryAsync(category, cancellationToken);
        await audit.AppendAsync(new CatalogAuditEntry(
            "Category",
            category.Id,
            "CategoryCreated",
            actorId,
            correlationId,
            0,
            0,
            timeProvider.GetUtcNow(),
            new Dictionary<string, object?>
            {
                ["displayName"] = category.DisplayName,
                ["parentId"] = category.ParentId
            }), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return category.Id;
    }
}
