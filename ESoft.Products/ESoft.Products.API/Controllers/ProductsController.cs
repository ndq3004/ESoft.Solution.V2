using ESoft.Products.API.Contracts.V1;
using ESoft.Products.Application.Products;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ESoft.Products.API.Controllers;

[ApiController]
[Route("api/v1/products")]
public sealed class ProductsController(PublicProductQueryService service, TimeProvider timeProvider) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [Obsolete("Use GET /api/v2/products.")]
    public async Task<ActionResult<ProductCollectionResponse>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        AddDeprecationHeaders();
        var result = await service.ListAsync(
            page,
            pageSize,
            null,
            null,
            timeProvider.GetUtcNow(),
            cancellationToken);
        AddPaginationHeaders(result.Page, result.PageSize, result.Total);
        var items = result.Items.Select(ToResponseOrNull).OfType<ProductResponse>().ToArray();
        return Ok(new ProductCollectionResponse(items, result.Total));
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [Obsolete("Use GET /api/v2/products/{productId}.")]
    public async Task<ActionResult<ProductResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        AddDeprecationHeaders();
        var product = await service.GetAsync(id, timeProvider.GetUtcNow(), cancellationToken);
        var response = product is null ? null : ToResponseOrNull(product);
        return response is null ? NotFound() : Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/quote")]
    [Obsolete("Use GET /api/v2/products/{productId}/variants/{variantId}/quote.")]
    public async Task<ActionResult<ProductQuoteResponse>> Quote(
        Guid id,
        [FromQuery] Guid? variantId,
        [FromQuery] DateTimeOffset? atUtc,
        CancellationToken cancellationToken)
    {
        AddDeprecationHeaders();
        var calculationTime = atUtc ?? timeProvider.GetUtcNow();
        var selectedVariantId = variantId;
        if (selectedVariantId is null)
        {
            var product = await service.GetAsync(id, calculationTime, cancellationToken);
            selectedVariantId = product?.DefaultVariantId;
        }

        if (selectedVariantId is null)
            return NotFound();

        var quote = await service.QuoteAsync(id, selectedVariantId.Value, calculationTime, cancellationToken);
        return quote is null ? NotFound() : Ok(new ProductQuoteResponse(
            quote.ProductId, quote.VariantId, quote.Sku, quote.DisplayName,
            quote.UnitPrice.Amount, quote.UnitPrice.Currency.Code, quote.PriceVersion, quote.CalculatedAtUtc));
    }

    private static ProductResponse? ToResponseOrNull(PublicProductSummary product)
    {
        var defaultVariant = product.DefaultVariant;
        if (defaultVariant?.UnitPrice is null || defaultVariant.Currency is null)
            return null;
        var primaryCategory = product.PrimaryCategoryId is { } primaryId
            ? product.Categories.SingleOrDefault(category => category.Id == primaryId)?.DisplayName ?? string.Empty
            : string.Empty;
        return new(
            product.Id,
            defaultVariant.Sku,
            product.Name,
            product.Description,
            primaryCategory,
            product.Brand?.DisplayName ?? string.Empty,
            defaultVariant.UnitPrice.Value,
            defaultVariant.Currency,
            product.Rating,
            true,
            defaultVariant.IsSellable);
    }

    private static ProductResponse? ToResponseOrNull(PublicProductDetail product)
    {
        var defaultVariant = product.DefaultVariantId is { } defaultId
            ? product.Variants.SingleOrDefault(variant => variant.Id == defaultId)
            : null;
        if (defaultVariant?.UnitPrice is null || defaultVariant.Currency is null)
            return null;
        var primaryCategory = product.PrimaryCategoryId is { } primaryId
            ? product.Categories.SingleOrDefault(category => category.Id == primaryId)?.DisplayName ?? string.Empty
            : string.Empty;
        return new(
            product.Id,
            defaultVariant.Sku,
            product.Name,
            product.Description,
            primaryCategory,
            product.Brand?.DisplayName ?? string.Empty,
            defaultVariant.UnitPrice.Value,
            defaultVariant.Currency,
            product.Rating,
            true,
            defaultVariant.IsSellable);
    }

    private void AddDeprecationHeaders()
    {
        Response.Headers.Append("Deprecation", "true");
        Response.Headers.Append("Link", "</api/v2/products>; rel=\"successor-version\"");
    }

    private void AddPaginationHeaders(int page, int pageSize, int total)
    {
        Response.Headers.Append("X-Page", page.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Response.Headers.Append("X-Page-Size", pageSize.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Response.Headers.Append("X-Total-Count", total.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (page > 1)
            Response.Headers.Append(
                "Link",
                $"</api/v1/products?page={page - 1}&pageSize={pageSize}>; rel=\"prev\"");
        if ((long)page * pageSize < total)
            Response.Headers.Append(
                "Link",
                $"</api/v1/products?page={page + 1}&pageSize={pageSize}>; rel=\"next\"");
    }

}
