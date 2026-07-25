namespace ESoft.Authorization.Abstractions;

/// <summary>
/// Provider-neutral, trusted identity data used to make an authorization decision.
/// Raw access tokens, HTTP context and mutable profile data must not be included.
/// </summary>
public sealed record PrincipalContext
{
    public PrincipalContext(
        Guid? principalId,
        Guid? customerId,
        Guid? tenantId,
        IEnumerable<string>? roles = null,
        IEnumerable<string>? permissions = null)
    {
        PrincipalId = principalId;
        CustomerId = customerId;
        TenantId = tenantId;
        Roles = Normalize(roles);
        Permissions = Normalize(permissions);
    }

    public Guid? PrincipalId { get; }
    public Guid? CustomerId { get; }
    public Guid? TenantId { get; }
    public IReadOnlySet<string> Roles { get; }
    public IReadOnlySet<string> Permissions { get; }

    private static IReadOnlySet<string> Normalize(IEnumerable<string>? values) =>
        new HashSet<string>(
            values?.Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                ?? [],
            StringComparer.OrdinalIgnoreCase);
}
