using ESoft.Search.API.Contracts.V2;
using ESoft.Search.Application;
using ESoft.Search.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Search.API.Controllers;

[ApiController]
[Route("api/v2/search/products")]
public sealed class SearchV2Controller(ProductSearchService service) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(SearchProductsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SearchProductsResponse>> Search(
        [FromQuery] SearchProductsRequest request,
        CancellationToken cancellationToken)
    {
        var attributes = request.Attributes?.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyCollection<string>)(pair.Value ?? []),
            StringComparer.OrdinalIgnoreCase);
        var result = await service.SearchAsync(new SearchRequest(
            request.Query,
            request.Category,
            request.Brand,
            request.MinimumPrice,
            request.MaximumPrice,
            request.MinimumRating,
            attributes,
            request.InStock,
            ParseSort(request.Sort),
            request.Page ?? 1,
            request.PageSize ?? SearchRequest.DefaultPageSize), cancellationToken);

        return Ok(new SearchProductsResponse(
            result.Items.Select(product => new SearchProductItemResponse(
                product.ProductId, product.Name, product.Description, product.Category,
                product.Brand, product.Price, product.Rating, product.InStock)).ToArray(),
            result.Total, result.Page, result.PageSize));
    }

    private static ProductSort ParseSort(string? sort) =>
        string.IsNullOrWhiteSpace(sort)
            ? ProductSort.Relevance
            : Enum.TryParse<ProductSort>(sort, ignoreCase: true, out var value)
                ? value
                : throw new ArgumentException($"Unsupported product sort '{sort}'.", nameof(sort));
}
