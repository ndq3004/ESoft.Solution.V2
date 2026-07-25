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

    private static ProductResponse ToResponse(Product product) => new(product.Id, product.Sku, product.Name, product.Description, product.Category, product.Brand, product.Price, product.Currency, product.Rating, product.IsActive, product.InStock);
}
