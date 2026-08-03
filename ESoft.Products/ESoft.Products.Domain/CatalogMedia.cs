namespace ESoft.Products.Domain;

public sealed record CatalogImage
{
    private CatalogImage()
    {
        AssetUri = null!;
        AltText = null!;
    }

    public CatalogImage(
        Guid id,
        string assetUri,
        string altText,
        int displayOrder,
        string? contentType = null,
        int? width = null,
        int? height = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Image ID is required.", nameof(id));
        if (!Uri.TryCreate(assetUri?.Trim(), UriKind.Absolute, out var parsedUri) ||
            (!string.Equals(parsedUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(parsedUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
            throw new CatalogValidationException(
                [new("CATALOG_IMAGE_URI_INVALID", "Image asset URI must be an absolute HTTP or HTTPS URI.")]);
        if (string.IsNullOrWhiteSpace(altText))
            throw new CatalogValidationException(
                [new("CATALOG_IMAGE_ALT_TEXT_REQUIRED", "Image alternative text is required.")]);
        if (displayOrder < 0 || width <= 0 || height <= 0)
            throw new CatalogValidationException(
                [new("CATALOG_IMAGE_METADATA_INVALID", "Image order and dimensions must be positive valid values.")]);

        Id = id;
        AssetUri = assetUri.Trim();
        AltText = altText.Trim();
        DisplayOrder = displayOrder;
        ContentType = string.IsNullOrWhiteSpace(contentType) ? null : contentType.Trim();
        Width = width;
        Height = height;
    }

    public Guid Id { get; }
    public string AssetUri { get; }
    public string AltText { get; }
    public int DisplayOrder { get; }
    public string? ContentType { get; }
    public int? Width { get; }
    public int? Height { get; }

    internal static CatalogImage[] Order(IEnumerable<CatalogImage> images)
    {
        var ordered = images.OrderBy(image => image.DisplayOrder).ThenBy(image => image.Id).ToArray();
        if (ordered.Select(image => image.Id).Distinct().Count() != ordered.Length)
            throw new CatalogConflictException(
                "CATALOG_IMAGE_ID_DUPLICATE",
                "Image IDs must be unique within a gallery.");

        return ordered;
    }
}
