namespace ESoft.Authorization.Abstractions;

/// <summary>
/// Minimal non-PII resource data required by a policy decision.
/// </summary>
public sealed record ResourceReference
{
    public ResourceReference(
        string type,
        string id,
        Guid? ownerCustomerId = null,
        Guid? tenantId = null,
        IReadOnlyDictionary<string, object?>? attributes = null)
    {
        if (string.IsNullOrWhiteSpace(type))
            throw new ArgumentException("Resource type is required.", nameof(type));
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Resource ID is required.", nameof(id));

        Type = type.Trim();
        Id = id.Trim();
        OwnerCustomerId = ownerCustomerId;
        TenantId = tenantId;
        Attributes = attributes is null
            ? EmptyAttributes
            : new Dictionary<string, object?>(attributes, StringComparer.OrdinalIgnoreCase);
    }

    private static readonly IReadOnlyDictionary<string, object?> EmptyAttributes =
        new Dictionary<string, object?>();

    public string Type { get; }
    public string Id { get; }
    public Guid? OwnerCustomerId { get; }
    public Guid? TenantId { get; }
    public IReadOnlyDictionary<string, object?> Attributes { get; }
}
