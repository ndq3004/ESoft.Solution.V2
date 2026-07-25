namespace ESoft.Authorization.Abstractions;

public sealed record AuthorizationRequest
{
    public AuthorizationRequest(
        PrincipalContext principal,
        string action,
        ResourceReference? resource = null,
        IReadOnlyDictionary<string, object?>? context = null)
    {
        ArgumentNullException.ThrowIfNull(principal);
        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("Authorization action is required.", nameof(action));

        Principal = principal;
        Action = action.Trim();
        Resource = resource;
        Context = context is null
            ? EmptyContext
            : new Dictionary<string, object?>(context, StringComparer.OrdinalIgnoreCase);
    }

    private static readonly IReadOnlyDictionary<string, object?> EmptyContext =
        new Dictionary<string, object?>();

    public PrincipalContext Principal { get; }
    public string Action { get; }
    public ResourceReference? Resource { get; }
    public IReadOnlyDictionary<string, object?> Context { get; }
}
