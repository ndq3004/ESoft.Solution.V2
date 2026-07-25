using System.Security.Cryptography;
using System.Text;
using ESoft.Authorization.Abstractions;

namespace ESoft.Authorization.Local;

public sealed class AuthorizationCacheKeyFactory : IAuthorizationCacheKeyFactory
{
    public AuthorizationCacheKey Create(AuthorizationRequest request, string policyVersion)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(policyVersion))
            throw new ArgumentException("Policy version is required.", nameof(policyVersion));

        var source = string.Join('|',
            policyVersion.Trim(),
            request.Principal.PrincipalId?.ToString() ?? "-",
            request.Principal.CustomerId?.ToString() ?? "-",
            request.Principal.TenantId?.ToString() ?? "-",
            Join(request.Principal.Roles),
            Join(request.Principal.Permissions),
            request.Action,
            request.Resource?.Type ?? "-",
            request.Resource?.Id ?? "-",
            request.Resource?.OwnerCustomerId?.ToString() ?? "-",
            request.Resource?.TenantId?.ToString() ?? "-",
            ResourceVersion(request));

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(source));
        return new AuthorizationCacheKey(Convert.ToHexString(hash));
    }

    private static string Join(IEnumerable<string> values) =>
        string.Join(',', values.Order(StringComparer.OrdinalIgnoreCase));

    private static string ResourceVersion(AuthorizationRequest request)
    {
        if (request.Context.TryGetValue(AuthorizationContextKeys.ResourceVersion, out var contextVersion))
            return contextVersion?.ToString() ?? "-";
        if (request.Resource?.Attributes.TryGetValue(
                AuthorizationContextKeys.ResourceVersion,
                out var resourceVersion) == true)
            return resourceVersion?.ToString() ?? "-";
        return "-";
    }
}
