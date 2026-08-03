namespace ESoft.Products.Domain;

public sealed record ProductAttribute
{
    private ProductAttribute()
    {
        Key = null!;
        NormalizedKey = null!;
        Value = null!;
    }

    public ProductAttribute(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new CatalogValidationException(
                [new("PRODUCT_ATTRIBUTE_KEY_REQUIRED", "A Product attribute key is required.")]);
        if (value is null)
            throw new CatalogValidationException(
                [new("PRODUCT_ATTRIBUTE_VALUE_REQUIRED", "A Product attribute value is required.")]);

        Key = key.Trim();
        NormalizedKey = Key.ToUpperInvariant();
        Value = value.Trim();
    }

    public string Key { get; }
    public string NormalizedKey { get; }
    public string Value { get; }
}
