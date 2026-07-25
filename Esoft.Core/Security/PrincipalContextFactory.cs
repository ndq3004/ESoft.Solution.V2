using System.Security.Claims;
using ESoft.Authorization.Abstractions;

namespace Esoft.Core.Security;

public interface IPrincipalContextFactory
{
    PrincipalContext Create(ClaimsPrincipal principal);
}

internal sealed class ClaimsPrincipalContextFactory : IPrincipalContextFactory
{
    public PrincipalContext Create(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        return new PrincipalContext(
            ReadPrincipalId(principal),
            ReadGuid(principal, EsoftClaims.CustomerId),
            ReadGuid(principal, EsoftClaims.TenantId),
            ReadValues(principal, EsoftClaims.Role),
            ReadValues(principal, EsoftClaims.Permission));
    }

    private static Guid? ReadPrincipalId(ClaimsPrincipal principal) =>
        ReadGuid(principal, EsoftClaims.InternalPrincipalId)
        ?? ReadGuid(principal, "sub")
        ?? ReadGuid(principal, ClaimTypes.NameIdentifier);

    private static Guid? ReadGuid(ClaimsPrincipal principal, string claimType) =>
        Guid.TryParse(principal.FindFirstValue(claimType), out var value) ? value : null;

    private static IEnumerable<string> ReadValues(ClaimsPrincipal principal, string claimType) =>
        principal.FindAll(claimType).SelectMany(claim =>
            claim.Value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
