using ESoft.Identity.Application;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Identity.API.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController(IdentityService service) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<UserAccountResult>> Register(RegisterUser request, CancellationToken cancellationToken)
    {
        var account = await service.RegisterAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = account.Id }, account);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserAccountResult>> Get(Guid id, CancellationToken cancellationToken)
    {
        var account = await service.GetAsync(id, cancellationToken);
        return account is null ? NotFound() : Ok(account);
    }

    [HttpPost("verify")]
    public async Task<IActionResult> Verify(VerifyCredentials request, CancellationToken cancellationToken) =>
        await service.VerifyCredentialsAsync(request.Email, request.Password, cancellationToken) ? NoContent() : Unauthorized();
}

public sealed record VerifyCredentials(string Email, string Password);
