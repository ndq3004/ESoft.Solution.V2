using ESoft.Products.API.Contracts.V2;
using ESoft.Products.Application.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Products.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v2/products")]
public sealed class ProductsV2Controller(PublicProductQueryService service, TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ProductCollectionResponse>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] Guid? brandId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await service.ListAsync(
            page,
            pageSize,
            categoryId,
            brandId,
            timeProvider.GetUtcNow(),
            cancellationToken);
        return Ok(new ProductCollectionResponse(
            result.Items.Select(ToResponse).ToArray(),
            result.Page,
            result.PageSize,
            result.Total));
    }

    [HttpGet("{productId:guid}")]
    public async Task<ActionResult<ProductDetailResponse>> Get(
        Guid productId,
        CancellationToken cancellationToken)
    {
        var product = await service.GetAsync(productId, timeProvider.GetUtcNow(), cancellationToken);
        return product is null ? NotFound() : Ok(ToResponse(product));
    }

    [HttpGet("{productId:guid}/variants/{variantId:guid}/quote")]
    public async Task<ActionResult<ProductVariantQuoteResponse>> Quote(
        Guid productId,
        Guid variantId,
        [FromQuery] DateTimeOffset? atUtc,
        CancellationToken cancellationToken)
    {
        var quote = await service.QuoteAsync(
            productId,
            variantId,
            atUtc ?? timeProvider.GetUtcNow(),
            cancellationToken);
        return quote is null
            ? NotFound()
            : Ok(new ProductVariantQuoteResponse(
                quote.ProductId,
                quote.VariantId,
                quote.Sku,
                quote.DisplayName,
                quote.UnitPrice.Amount,
                quote.UnitPrice.Currency.Code,
                quote.PriceVersion,
                quote.CalculatedAtUtc));
    }

    [HttpPost("variant-snapshots")]
    public async Task<ActionResult<VariantSnapshotBatchResponse>> VariantSnapshots(
        VariantSnapshotBatchRequest request,
        CancellationToken cancellationToken)
    {
        if (request.VariantIds is null)
            return BadRequest(new ProblemDetails { Title = "Variant ids are required.", Status = StatusCodes.Status400BadRequest });
        if (request.VariantIds.Count > 200)
            return BadRequest(new ProblemDetails { Title = "At most 200 variants can be requested.", Status = StatusCodes.Status400BadRequest });
        var snapshots = await service.GetVariantSnapshotsAsync(
            request.VariantIds,
            timeProvider.GetUtcNow(),
            cancellationToken);
        return Ok(new VariantSnapshotBatchResponse(snapshots.Select(x => new ProductVariantSnapshotResponse(
            x.ProductId,
            x.VariantId,
            x.ProductName,
            x.Sku,
            x.UnitPrice,
            x.Currency,
            x.PriceVersion,
            x.Availability,
            x.AvailabilityAsOfUtc,
            x.IsSellable,
            x.CalculatedAtUtc)).ToArray()));
    }

    private static ProductSummaryResponse ToResponse(PublicProductSummary product) =>
        new(
            product.Id,
            product.Name,
            product.Description,
            product.Rating,
            ToResponse(product.Brand),
            product.Categories.Select(ToResponse).ToArray(),
            product.PrimaryCategoryId,
            product.DefaultVariantId,
            product.DefaultVariant is null ? null : ToResponse(product.DefaultVariant),
            product.Images.Select(ToResponse).ToArray());

    private static ProductDetailResponse ToResponse(PublicProductDetail product) =>
        new(
            product.Id,
            product.Name,
            product.Description,
            product.Rating,
            ToResponse(product.Brand),
            product.Categories.Select(ToResponse).ToArray(),
            product.PrimaryCategoryId,
            product.Attributes,
            product.OptionDefinitions.Select(option => new ProductOptionDefinitionResponse(
                option.Id,
                option.Key,
                option.DisplayName,
                option.DisplayOrder)).ToArray(),
            product.DefaultVariantId,
            product.Variants.Select(ToResponse).ToArray(),
            product.Images.Select(ToResponse).ToArray());

    private static ProductVariantResponse ToResponse(PublicProductVariant variant) =>
        new(
            variant.Id,
            variant.Sku,
            variant.IsActive,
            variant.Options,
            variant.UnitPrice,
            variant.Currency,
            variant.PriceVersion,
            variant.Availability,
            variant.AvailabilityAsOfUtc,
            variant.IsSellable,
            variant.Images.Select(ToResponse).ToArray());

    private static BrandResponse? ToResponse(PublicBrand? brand) =>
        brand is null ? null : new BrandResponse(brand.Id, brand.DisplayName);

    private static CategoryResponse ToResponse(PublicCategory category) =>
        new(category.Id, category.DisplayName, category.ParentId);

    private static CatalogImageResponse ToResponse(PublicCatalogImage image) =>
        new(
            image.Id,
            image.AssetUri,
            image.AltText,
            image.DisplayOrder,
            image.ContentType,
            image.Width,
            image.Height);
}
