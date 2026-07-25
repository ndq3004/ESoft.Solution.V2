using System.Security.Claims;
using ESoft.Identity.API.Contracts.V1;
using ESoft.Identity.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Identity.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/accounts")]
public sealed class AccountsController(IdentityMappingService service) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<AccountResponse>> GetMe(CancellationToken cancellationToken)
    {
        var (issuer, subject) = ExternalKey();
        var account = await service.ResolveAsync(issuer, subject, cancellationToken);
        return account is null ? NotFound() : Ok(ToResponse(account));
    }

    [HttpPost("me/provision")]
    public async Task<ActionResult<AccountResponse>> ProvisionMe(CancellationToken cancellationToken)
    {
        var (issuer, subject) = ExternalKey();
        var provider = User.FindFirstValue("idp") ?? "MicrosoftEntraExternalId";
        var account = await service.ProvisionCustomerAsync(
            new ExternalPrincipalInput(
                provider,
                issuer,
                subject,
                User.FindFirstValue("email") ?? User.FindFirstValue("preferred_username"),
                User.FindFirstValue("name")),
            cancellationToken);
        return Ok(ToResponse(account));
    }

    private (string Issuer, string Subject) ExternalKey()
    {
        var issuer = User.FindFirstValue("iss");
        var subject = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(subject))
            throw new InvalidOperationException("Authenticated token does not contain stable issuer and subject claims.");
        return (issuer, subject);
    }

    private static AccountResponse ToResponse(IdentityMappingResult account) =>
        new(account.InternalPrincipalId, account.CustomerId, account.Email, account.DisplayName);
}
