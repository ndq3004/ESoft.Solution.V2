namespace ESoft.Authorization.Abstractions;

public sealed record AuthorizationCacheKey
{
    public AuthorizationCacheKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Authorization cache key is required.", nameof(value));
        Value = value.Trim();
    }

    public string Value { get; }
}

public interface IAuthorizationCacheKeyFactory
{
    AuthorizationCacheKey Create(AuthorizationRequest request, string policyVersion);
}

public static class AuthorizationContextKeys
{
    public const string ResourceVersion = "authorizationResourceVersion";
}
