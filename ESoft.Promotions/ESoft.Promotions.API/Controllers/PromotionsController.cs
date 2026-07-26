using ESoft.Promotions.API.Contracts.V1;
using ESoft.Promotions.Application;
using ESoft.Promotions.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;
using Esoft.Core.Api;

namespace ESoft.Promotions.API.Controllers;

[ApiController]
[Route("api/v1/promotions")]
public sealed class PromotionsController(
    PromotionService service,
    IAuditEventWriter audit) : ControllerBase
{
    [Authorize(Policy = EsoftPolicies.PromotionsManage)]
    [HttpPost]
    public async Task<ActionResult<PromotionResponse>> Create(
        CreatePromotionRequest request,
        CancellationToken cancellationToken)
    {
        var promotion = await service.CreateAsync(new CreatePromotion(
            request.Code,
            ParseDiscountType(request.DiscountType),
            request.Value,
            request.MinimumSpend,
            request.Currency,
            request.StartsAt,
            request.EndsAt), cancellationToken);
        audit.Write(new AuditEvent(
            "promotion.created",
            "Promotion",
            promotion.Id.ToString(),
            "Succeeded",
            DateTimeOffset.UtcNow,
            Details: new Dictionary<string, object?>
            {
                ["Code"] = promotion.Code,
                ["DiscountType"] = promotion.DiscountType.ToString(),
                ["Currency"] = promotion.Currency
            }));
        return Created($"/api/v1/promotions/{promotion.Code}", ToResponse(promotion));
    }

    [AllowAnonymous]
    [HttpPost("evaluate")]
    public async Task<ActionResult<PromotionEvaluationResponse>> Evaluate(
        EvaluatePromotionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await service.EvaluateAsync(
            request.Code,
            request.Subtotal,
            request.Currency,
            request.CalculationTimeUtc ?? DateTimeOffset.UtcNow,
            cancellationToken);
        return Ok(new PromotionEvaluationResponse(
            result.Code,
            result.Discount,
            result.Total,
            result.Applied,
            result.Currency,
            result.CalculationTimeUtc));
    }

    private static DiscountType ParseDiscountType(string discountType) =>
        Enum.TryParse<DiscountType>(discountType, true, out var value)
            ? value
            : throw new ArgumentException($"Unsupported discount type '{discountType}'.", nameof(discountType));

    private static PromotionResponse ToResponse(Promotion promotion) =>
        new(
            promotion.Id,
            promotion.Code,
            promotion.DiscountType.ToString(),
            promotion.Value,
            promotion.MinimumSpend,
            promotion.StartsAt,
            promotion.EndsAt,
            promotion.Currency);
}
