using Esoft.Core.Security;
using ESoft.Search.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Search.API.Controllers;

[ApiController]
[Authorize(Policy = EsoftPolicies.CatalogIndex)]
[Route("api/v1/admin/search/rebuild")]
public sealed class SearchRebuildController(CatalogRebuildService service) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<object>> Rebuild(CancellationToken cancellationToken)
    {
        var indexed = await service.RebuildAsync(cancellationToken);
        return Ok(new { indexed });
    }
}
