using Esoft.Core.Security;
using ESoft.Products.API.Contracts.Admin;
using ESoft.Products.Application.Taxonomy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Products.API.Controllers;

[ApiController]
[Route("api/v1/admin/catalog")]
[Authorize(Policy = EsoftPolicies.CatalogManage)]
public sealed class AdminTaxonomyController(
    TaxonomyCommandHandlers handlers,
    ICurrentPrincipal currentPrincipal) : CatalogAdminControllerBase(currentPrincipal)
{
    [HttpPost("brands")]
    public Task<IActionResult> CreateBrand(CreateBrandRequest request, CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            var id = await handlers.HandleAsync(
                new CreateBrandCommand(request.DisplayName, request.IsActive),
                ActorId,
                CorrelationId,
                cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new CatalogMutationResponse(id, 0));
        });

    [HttpPost("categories")]
    public Task<IActionResult> CreateCategory(
        CreateCategoryRequest request,
        CancellationToken cancellationToken) => ExecuteAsync(async () =>
    {
        var id = await handlers.HandleAsync(
            new CreateCategoryCommand(
                request.DisplayName,
                request.ParentId,
                request.IsActive,
                request.SortOrder),
            ActorId,
            CorrelationId,
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new CatalogMutationResponse(id, 0));
    });
}
