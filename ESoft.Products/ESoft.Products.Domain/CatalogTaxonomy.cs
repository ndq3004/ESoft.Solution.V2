namespace ESoft.Products.Domain;

public sealed class Brand
{
    public Brand(Guid id, string displayName, bool isActive)
    {
        if (id == Guid.Empty) throw new ArgumentException("Brand ID is required.", nameof(id));
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        Id = id;
        DisplayName = displayName.Trim();
        NormalizedName = DisplayName.ToUpperInvariant();
        IsActive = isActive;
    }

    public Guid Id { get; }
    public string NormalizedName { get; }
    public string DisplayName { get; }
    public bool IsActive { get; private set; }
}

public sealed class Category
{
    public Category(Guid id, string displayName, Guid? parentId, bool isActive, int sortOrder)
    {
        if (id == Guid.Empty) throw new ArgumentException("Category ID is required.", nameof(id));
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        if (parentId == id)
            throw new CatalogConflictException("CATEGORY_ANCESTOR_CYCLE", "A Category cannot be its own parent.");

        Id = id;
        DisplayName = displayName.Trim();
        NormalizedName = DisplayName.ToUpperInvariant();
        ParentId = parentId;
        IsActive = isActive;
        SortOrder = sortOrder;
    }

    public Guid Id { get; }
    public string NormalizedName { get; }
    public string DisplayName { get; }
    public Guid? ParentId { get; private set; }
    public bool IsActive { get; private set; }
    public int SortOrder { get; private set; }

    public void SetParent(Guid? parentId, IEnumerable<Guid> parentAncestorIds)
    {
        if (parentId == Id || parentAncestorIds.Contains(Id))
            throw new CatalogConflictException(
                "CATEGORY_ANCESTOR_CYCLE",
                "The selected parent would create a Category ancestor cycle.");

        ParentId = parentId;
    }
}
