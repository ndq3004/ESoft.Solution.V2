using ESoft.Search.API.Contracts.V1;
using ESoft.Search.Application;
using ESoft.Search.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;

namespace ESoft.Search.API.Controllers;

[ApiController]
[Route("api/v1/search/products")]
[Obsolete("Use GET /api/v2/search/products. Indexing is performed from catalog events or the protected rebuild endpoint.")]
public sealed class SearchController(ProductSearchService service) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<ProductSearchResponse>> Search(
        [FromQuery] ProductSearchRequest request,
        CancellationToken cancellationToken)
    {
        var products = await service.SearchAsync(new ProductSearch(
            request.Query,
            request.Category,
            request.Brand,
            request.MinimumPrice,
            request.MaximumPrice,
            request.InStock,
            ParseSort(request.Sort)), cancellationToken);

        var items = products.Select(ToResponse).ToArray();
        return Ok(new ProductSearchResponse(items, items.Length));
    }

    [Authorize(Policy = EsoftPolicies.CatalogIndex)]
    [HttpPut("{productId:guid}")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public async Task<IActionResult> Index(
        Guid productId,
        IndexProductRequest request,
        CancellationToken cancellationToken)
    {
        await service.IndexAsync(new SearchProduct(productId, request.Name, request.Description, request.Category, request.Brand, request.Price, request.Rating, request.InStock), cancellationToken);
        return NoContent();
    }

    private static ProductSort ParseSort(string? sort) =>
        string.IsNullOrWhiteSpace(sort)
            ? ProductSort.Relevance
            : Enum.TryParse<ProductSort>(sort, true, out var value)
                ? value
                : throw new ArgumentException($"Unsupported product sort '{sort}'.", nameof(sort));

    private static SearchProductResponse ToResponse(SearchProduct product) =>
        new(
            product.ProductId,
            product.Name,
            product.Description,
            product.Category,
            product.Brand,
            product.Price,
            product.Rating,
            product.InStock);
}
