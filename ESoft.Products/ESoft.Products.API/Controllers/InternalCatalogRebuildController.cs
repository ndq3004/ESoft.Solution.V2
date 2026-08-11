using Esoft.Core.Security;
using ESoft.Products.API.Contracts.Internal;
using ESoft.Products.Application.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Products.API.Controllers;

[ApiController]
[Authorize(Policy = EsoftPolicies.CatalogIndex)]
[Route("api/v1/internal/catalog/search-rebuild")]
public sealed class InternalCatalogRebuildController(PublicProductQueryService service, TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SearchRebuildPageResponse>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        var result = await service.ListAsync(page, pageSize, null, null, timeProvider.GetUtcNow(), cancellationToken);
        return Ok(new SearchRebuildPageResponse(
            result.Items.Select(product => new SearchRebuildProductResponse(
                product.Id, product.SourceVersion, product.PublishedAtUtc ?? DateTimeOffset.UnixEpoch)).ToArray(),
            result.Page, result.PageSize, result.Total));
    }
}
