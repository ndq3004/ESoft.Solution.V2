using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Esoft.Core.Security;

public interface ICurrentPrincipal
{
    bool IsAuthenticated { get; }
    string? Subject { get; }
    string? Issuer { get; }
    Guid? InternalPrincipalId { get; }
    Guid? CustomerId { get; }
}

internal sealed class HttpCurrentPrincipal(IHttpContextAccessor accessor) : ICurrentPrincipal
{
    private ClaimsPrincipal Principal => accessor.HttpContext?.User ?? new ClaimsPrincipal();

    public bool IsAuthenticated => Principal.Identity?.IsAuthenticated == true;
    public string? Subject => Principal.FindFirstValue("sub")
        ?? Principal.FindFirstValue(ClaimTypes.NameIdentifier);
    public string? Issuer => Principal.FindFirst("iss")?.Value;
    public Guid? InternalPrincipalId => ReadGuid(EsoftClaims.InternalPrincipalId);
    public Guid? CustomerId => ReadGuid(EsoftClaims.CustomerId);

    private Guid? ReadGuid(string claimType) =>
        Guid.TryParse(Principal.FindFirstValue(claimType), out var value) ? value : null;
}
