using ESoft.Identity.API.Contracts.V1;
using ESoft.Identity.Application;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Identity.API.Controllers;

[ApiController]
[Route("api/v1/accounts")]
public sealed class AccountsController(IdentityService service) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AccountResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var account = await service.GetAsync(id, cancellationToken);
        return account is null
            ? NotFound()
            : Ok(new AccountResponse(account.Id, account.Email, account.DisplayName));
    }
}
