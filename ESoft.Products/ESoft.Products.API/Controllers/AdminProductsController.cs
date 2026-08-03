using Esoft.Core.Security;
using ESoft.Products.API.Contracts.Admin;
using ESoft.Products.Application.Products;
using ESoft.Products.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Products.API.Controllers;

[ApiController]
[Route("api/v1/admin/catalog/products")]
[Authorize(Policy = EsoftPolicies.CatalogManage)]
public sealed class AdminProductsController(
    ProductCommandHandlers handlers,
    ICurrentPrincipal currentPrincipal) : CatalogAdminControllerBase(currentPrincipal)
{
    [HttpPost]
    public Task<IActionResult> Create(CreateProductRequest request, CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var result = await handlers.HandleAsync(
                new CreateProductCommand(
                    request.Name,
                    request.Description,
                    request.BrandId,
                    RequiredIdempotencyKey),
                ActorId,
                CorrelationId,
                cancellationToken);
            return StatusCode(
                StatusCodes.Status201Created,
                new CatalogMutationResponse(result.Id, result.Version));
        });

    [HttpPost("{productId:guid}/variants")]
    public Task<IActionResult> AddVariant(
        Guid productId,
        AddVariantRequest request,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
    {
        var result = await handlers.HandleAsync(
            new AddVariantCommand(
                productId,
                ExpectedVersion,
                request.Sku,
                request.OptionValues,
                request.IsDefault),
            ActorId,
            CorrelationId,
            cancellationToken);
        return StatusCode(
            StatusCodes.Status201Created,
            new CatalogMutationResponse(result.Id, result.Version));
    });

    [HttpPut("{productId:guid}")]
    public Task<IActionResult> Update(
        Guid productId,
        UpdateProductRequest request,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
    {
        var result = await handlers.HandleAsync(
            new UpdateProductCommand(
                productId,
                ExpectedVersion,
                request.Name,
                request.Description,
                request.BrandId,
                request.CategoryIds,
                request.PrimaryCategoryId,
                request.Attributes),
            ActorId,
            CorrelationId,
            cancellationToken);
        return Ok(new CatalogMutationResponse(result.Id, result.Version));
    });

    [HttpPut("{productId:guid}/images")]
    public Task<IActionResult> ReplaceProductImages(
        Guid productId,
        ReplaceCatalogImagesRequest request,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
    {
        var result = await handlers.HandleAsync(
            new ReplaceProductImagesCommand(productId, ExpectedVersion, ToInputs(request.Images)),
            ActorId,
            CorrelationId,
            cancellationToken);
        return Ok(new CatalogMutationResponse(result.Id, result.Version));
    });

    [HttpPut("{productId:guid}/options")]
    public Task<IActionResult> ReplaceProductOptionDefinitions(
        Guid productId,
        ReplaceProductOptionDefinitionsRequest request,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
    {
        var result = await handlers.HandleAsync(
            new ReplaceProductOptionDefinitionsCommand(
                productId,
                ExpectedVersion,
                request.Options.Select(option => new ProductOptionDefinitionInput(
                    option.Id,
                    option.Key,
                    option.DisplayName,
                    option.DisplayOrder)).ToArray()),
            ActorId,
            CorrelationId,
            cancellationToken);
        return Ok(new CatalogMutationResponse(result.Id, result.Version));
    });

    [HttpPut("{productId:guid}/variants/{variantId:guid}/images")]
    public Task<IActionResult> ReplaceVariantImages(
        Guid productId,
        Guid variantId,
        ReplaceCatalogImagesRequest request,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
    {
        var result = await handlers.HandleAsync(
            new ReplaceVariantImagesCommand(productId, variantId, ExpectedVersion, ToInputs(request.Images)),
            ActorId,
            CorrelationId,
            cancellationToken);
        return Ok(new CatalogMutationResponse(result.Id, result.Version));
    });

    [HttpPost("{productId:guid}/variants/{variantId:guid}/prices")]
    public Task<IActionResult> ScheduleBasePrice(
        Guid productId,
        Guid variantId,
        ScheduleBasePriceRequest request,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
    {
        var result = await handlers.HandleAsync(
            new ScheduleBasePriceCommand(
                productId,
                variantId,
                ExpectedVersion,
                request.PriceVersion,
                request.Amount,
                request.Currency,
                request.EffectiveFromUtc,
                request.EffectiveToUtc),
            ActorId,
            CorrelationId,
            cancellationToken);
        return StatusCode(
            StatusCodes.Status201Created,
            new CatalogMutationResponse(result.Id, result.Version));
    });

    [HttpPost("{productId:guid}/lifecycle")]
    public Task<IActionResult> ChangeLifecycle(
        Guid productId,
        ChangeProductLifecycleRequest request,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
    {
        var result = await handlers.HandleAsync(
            new ChangeProductLifecycleCommand(
                productId,
                ExpectedVersion,
                request.Target,
                request.OccurredAtUtc),
            ActorId,
            CorrelationId,
            cancellationToken);
        return Ok(new CatalogMutationResponse(result.Id, result.Version));
    });

    private static CatalogImageInput[] ToInputs(IEnumerable<CatalogImageRequest> images) =>
        images.Select(image => new CatalogImageInput(
            image.Id,
            image.AssetUri,
            image.AltText,
            image.DisplayOrder,
            image.ContentType,
            image.Width,
            image.Height)).ToArray();
}

public abstract class CatalogAdminControllerBase(ICurrentPrincipal currentPrincipal) : ControllerBase
{
    protected string ActorId => currentPrincipal.Subject
        ?? currentPrincipal.InternalPrincipalId?.ToString()
        ?? throw new InvalidOperationException("An authenticated catalog actor ID is required.");

    protected Guid CorrelationId =>
        Guid.TryParseExact(HttpContext.TraceIdentifier, "D", out var correlationId)
            ? correlationId
            : throw new InvalidOperationException("A canonical correlation ID is required.");

    protected string RequiredIdempotencyKey
    {
        get
        {
            if (!Request.Headers.TryGetValue("Idempotency-Key", out var values) || values.Count == 0)
                throw new CatalogIdempotencyKeyException(
                    "IDEMPOTENCY_KEY_REQUIRED",
                    "Idempotency-Key is required when creating a Product.");
            if (values.Count != 1)
                throw new CatalogIdempotencyKeyException(
                    "IDEMPOTENCY_KEY_INVALID",
                    "Exactly one Idempotency-Key value is required.");
            return values[0]!;
        }
    }

    protected long ExpectedVersion
    {
        get
        {
            var value = Request.Headers.IfMatch.ToString().Trim();
            if (value.StartsWith("W/", StringComparison.OrdinalIgnoreCase))
                value = value[2..].Trim();
            value = value.Trim('"');
            if (long.TryParse(value, out var version) && version >= 0)
                return version;
            throw new CatalogRequestException("A non-negative If-Match catalog version is required.");
        }
    }

    protected async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (CatalogValidationException exception)
        {
            return ProblemResult(
                StatusCodes.Status422UnprocessableEntity,
                "Catalog validation failed.",
                new Dictionary<string, object?> { ["violations"] = exception.Violations });
        }
        catch (CatalogIdempotencyKeyException exception)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                exception.Message,
                new Dictionary<string, object?> { ["code"] = exception.Code });
        }
        catch (CatalogConcurrencyException exception)
        {
            return ProblemResult(
                StatusCodes.Status409Conflict,
                "The catalog item has changed.",
                new Dictionary<string, object?> { ["currentVersion"] = exception.CurrentVersion });
        }
        catch (CatalogConflictException exception)
        {
            return ProblemResult(
                StatusCodes.Status409Conflict,
                exception.Message,
                new Dictionary<string, object?> { ["code"] = exception.Code });
        }
        catch (DbUpdateConcurrencyException)
        {
            return ProblemResult(
                StatusCodes.Status409Conflict,
                "The catalog item changed while the command was being saved.",
                new Dictionary<string, object?> { ["code"] = "PRODUCT_VERSION_CONFLICT" });
        }
        catch (KeyNotFoundException exception)
        {
            return ProblemResult(StatusCodes.Status404NotFound, exception.Message);
        }
        catch (CatalogRequestException exception)
        {
            return ProblemResult(StatusCodes.Status400BadRequest, exception.Message);
        }
    }

    private ObjectResult ProblemResult(
        int status,
        string detail,
        IReadOnlyDictionary<string, object?>? extensions = null)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = status switch
            {
                StatusCodes.Status400BadRequest => "Bad Request",
                StatusCodes.Status404NotFound => "Not Found",
                StatusCodes.Status409Conflict => "Conflict",
                StatusCodes.Status422UnprocessableEntity => "Unprocessable Entity",
                _ => "Catalog request failed"
            },
            Detail = detail,
            Type = $"https://httpstatuses.com/{status}"
        };
        problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
        problem.Extensions["correlationId"] = HttpContext.TraceIdentifier;
        if (extensions is not null)
            foreach (var extension in extensions)
                problem.Extensions[extension.Key] = extension.Value;
        return new ObjectResult(problem) { StatusCode = status };
    }

    private sealed class CatalogRequestException(string message) : InvalidOperationException(message);
}
