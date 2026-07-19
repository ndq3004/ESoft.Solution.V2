using ESoft.Promotions.Application;
using ESoft.Promotions.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.Promotions.API.Controllers;

[ApiController]
[Route("api/v1/promotions")]
public sealed class PromotionsController(PromotionService service) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Promotion>> Create(CreatePromotion request, CancellationToken cancellationToken)
    {
        var promotion = await service.CreateAsync(request, cancellationToken);
        return Created($"/api/v1/promotions/{promotion.Code}", promotion);
    }

    [HttpPost("evaluate")]
    public async Task<ActionResult<DiscountResult>> Evaluate(EvaluatePromotion request, CancellationToken cancellationToken) =>
        Ok(await service.EvaluateAsync(request.Code, request.Subtotal, DateTimeOffset.UtcNow, cancellationToken));
}

public sealed record EvaluatePromotion(string Code, decimal Subtotal);
