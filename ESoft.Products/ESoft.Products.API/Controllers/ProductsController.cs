using ESoft.Products.API.Contracts.V1;
using ESoft.Products.Application;
using ESoft.Products.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ESoft.Products.API.Controllers;

[ApiController]
[Route("api/v1/products")]
public sealed class ProductsController(ProductCatalogService service) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<ProductCollectionResponse>> List(CancellationToken cancellationToken)
    {
        var items = (await service.ListAsync(cancellationToken)).Select(ToResponse).ToArray();
        return Ok(new ProductCollectionResponse(items, items.Length));
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var product = await service.FindAsync(id, cancellationToken);
        return product is null ? NotFound() : Ok(ToResponse(product));
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/quote")]
    public async Task<ActionResult<ProductQuoteResponse>> Quote(
        Guid id,
        [FromQuery] Guid? variantId,
        [FromQuery] DateTimeOffset? atUtc,
        CancellationToken cancellationToken)
    {
        var quote = await service.QuoteAsync(id, variantId, atUtc ?? DateTimeOffset.UtcNow, cancellationToken);
        return quote is null ? NotFound() : Ok(new ProductQuoteResponse(
            quote.ProductId, quote.VariantId, quote.Sku, quote.DisplayName,
            quote.UnitPrice.Amount, quote.UnitPrice.Currency.Code, quote.PriceVersion, quote.CalculatedAtUtc));
    }

    private static ProductResponse ToResponse(Product product) => new(product.Id, product.Sku, product.Name, product.Description, product.Category, product.Brand, product.Price, product.Currency, product.Rating, product.IsActive, product.InStock);
}
