using ESoft.Search.Application;
using ESoft.Search.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Search.API.Controllers;

[ApiController]
[Route("api/v1/search/products")]
public sealed class SearchController(ProductSearchService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<SearchProduct>>> Search([FromQuery] ProductSearch request, CancellationToken cancellationToken) =>
        Ok(await service.SearchAsync(request, cancellationToken));

    [HttpPut("{productId:guid}")]
    public async Task<IActionResult> Index(Guid productId, IndexProduct request, CancellationToken cancellationToken)
    {
        await service.IndexAsync(new SearchProduct(productId, request.Name, request.Description, request.Category, request.Brand, request.Price, request.Rating, request.InStock), cancellationToken);
        return NoContent();
    }
}

public sealed record IndexProduct(string Name, string Description, string Category, string Brand, decimal Price, decimal Rating, bool InStock);
