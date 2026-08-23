using ESoft.Promotions.API.Contracts.V1;
using ESoft.Promotions.Application;
using ESoft.Promotions.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Esoft.Core.Api;
using Esoft.Core.Security;

namespace ESoft.Promotions.API.Controllers;

[ApiController]
[Route("api/v1/promotions")]
public sealed class PromotionsController(PromotionService service, IAuditEventWriter audit, PromotionMetrics metrics) : ControllerBase
{
    [Authorize(Policy = EsoftPolicies.PromotionsManage)]
    [HttpPost]
    public async Task<ActionResult<PromotionResponse>> Create(CreatePromotionRequest request, CancellationToken ct)
    {
        var promotion = await service.CreateAsync(ToCreate(request), ct); Audit("promotion.created", promotion); SetEtag(promotion); return Created($"/api/v1/promotions/{promotion.Code}", ToResponse(promotion));
    }
    [Authorize(Policy = EsoftPolicies.PromotionsManage)]
    [HttpPut("{code}")]
    public async Task<ActionResult<PromotionResponse>> Update(string code, UpdatePromotionRequest request, CancellationToken ct)
    {
        var promotion = await service.UpdateAsync(code, new UpdatePromotion(Parse(request.DiscountType), request.Value, request.MinimumSpend, request.Currency, request.StartsAt, request.EndsAt, request.UsageLimit, request.PerCustomerLimit, request.ProductIds, request.Categories, request.CustomerIds, request.Priority, request.Stackable), RequiredVersion(), ct);
        if (promotion is null) return NotFound(); Audit("promotion.updated", promotion); SetEtag(promotion); return Ok(ToResponse(promotion));
    }
    [Authorize(Policy = EsoftPolicies.PromotionsManage)]
    [HttpPost("{code}/activate")]
    public Task<ActionResult<PromotionResponse>> Activate(string code, CancellationToken ct) => SetActive(code, true, ct);
    [Authorize(Policy = EsoftPolicies.PromotionsManage)]
    [HttpPost("{code}/deactivate")]
    public Task<ActionResult<PromotionResponse>> Deactivate(string code, CancellationToken ct) => SetActive(code, false, ct);
    [AllowAnonymous]
    [HttpPost("evaluate")]
    public async Task<ActionResult<PromotionEvaluationResponse>> Evaluate(EvaluatePromotionRequest request, CancellationToken ct)
    {
        var result = await service.EvaluateAsync(ToInput(request), ct); metrics.Evaluations.Add(1); foreach (var item in result.Candidates.Where(x => !x.Eligible)) metrics.Rejections.Add(1, new KeyValuePair<string, object?>("reason", item.RejectionReason)); return Ok(ToResponse(result));
    }
    [Authorize]
    [HttpPost("redemptions/reserve")]
    public async Task<ActionResult> Reserve(ESoft.Promotions.API.Contracts.V1.PromotionReservationRequest request, CancellationToken ct)
    {
        var result = await service.ReserveAsync(new ESoft.Promotions.Application.PromotionReservationRequest(request.OrderId, ToInput(request.Evaluation) with { CustomerId = request.CustomerId }), ct);
        metrics.Redemptions.Add(1, new KeyValuePair<string, object?>("outcome", result.Succeeded ? "reserved" : result.RejectionReason));
        return result.Succeeded ? Ok(result) : Conflict(new ProblemDetails { Title = "Promotion cannot be reserved.", Detail = result.RejectionReason, Status = StatusCodes.Status409Conflict });
    }
    [Authorize]
    [HttpPost("redemptions/consume")]
    public Task<ActionResult> Consume(PromotionTransitionRequest request, CancellationToken ct) => Transition(request, PromotionRedemptionStatus.Consumed, ct);
    [Authorize]
    [HttpPost("redemptions/release")]
    public Task<ActionResult> Release(PromotionTransitionRequest request, CancellationToken ct) => Transition(request, PromotionRedemptionStatus.Released, ct);

    private async Task<ActionResult> Transition(PromotionTransitionRequest request, PromotionRedemptionStatus status, CancellationToken ct) => await service.TransitionAsync(request.PromotionId, request.CustomerId, request.OrderId, status, ct) ? Ok() : NotFound();
    private async Task<ActionResult<PromotionResponse>> SetActive(string code, bool active, CancellationToken ct) { var promotion = await service.SetActiveAsync(code, active, TryVersion(), ct); if (promotion is null) return NotFound(); Audit(active ? "promotion.activated" : "promotion.deactivated", promotion); SetEtag(promotion); return Ok(ToResponse(promotion)); }
    private int RequiredVersion() => TryVersion() ?? throw new ArgumentException("If-Match with the promotion version is required.");
    private int? TryVersion() { var raw = Request.Headers.IfMatch.ToString().Trim('"'); return int.TryParse(raw, out var version) ? version : null; }
    private void Audit(string action, Promotion promotion) => audit.Write(new AuditEvent(action, "Promotion", promotion.Id.ToString(), "Succeeded", DateTimeOffset.UtcNow, Details: new Dictionary<string, object?> { ["Code"] = promotion.Code, ["Version"] = promotion.Version }));
    private void SetEtag(Promotion promotion) => Response.Headers.ETag = $"\"{promotion.Version}\"";
    private static CreatePromotion ToCreate(CreatePromotionRequest x) => new(x.Code, Parse(x.DiscountType), x.Value, x.MinimumSpend, x.Currency, x.StartsAt, x.EndsAt, x.UsageLimit, x.PerCustomerLimit, x.ProductIds, x.Categories, x.CustomerIds, x.Priority, x.Stackable);
    private static PromotionEvaluationInput ToInput(EvaluatePromotionRequest x) => new(x.CustomerId, (x.Lines ?? []).Select(l => new PromotionLine(l.ProductId, l.LineSubtotal, l.Categories ?? [])).ToArray(), x.Subtotal, x.Currency, x.CalculationTimeUtc ?? DateTimeOffset.UtcNow, x.Codes);
    private static PromotionEvaluationResponse ToResponse(PromotionEvaluation x) => new(x.DiscountTotal, x.PayableSubtotal, x.FreeShipping, x.Currency, x.CalculationTimeUtc, x.Candidates.Select(ToResponse).ToArray(), x.Applied.Select(ToResponse).ToArray());
    private static PromotionCandidateResponse ToResponse(PromotionCandidate x) => new(x.Code, x.PromotionId, x.PromotionVersion, x.Discount, x.Eligible, x.RejectionReason, x.FreeShipping, x.Priority, x.Stackable);
    private static PromotionResponse ToResponse(Promotion x) => new(x.Id, x.Code, x.DiscountType.ToString(), x.Value, x.MinimumSpend, x.StartsAt, x.EndsAt, x.Currency, x.IsActive, x.Version, x.UsageLimit, x.PerCustomerLimit, x.ProductIds.ToArray(), x.Categories.ToArray(), x.CustomerIds.ToArray(), x.Priority, x.Stackable);
    private static DiscountType Parse(string value) => Enum.TryParse<DiscountType>(value, true, out var type) ? type : throw new ArgumentException($"Unsupported discount type '{value}'.");
}
