using ESoft.Commerce.Primitives;
using ESoft.Promotions.Domain;

namespace ESoft.Promotions.Application;

public sealed class PromotionService(IPromotionRepository repository)
{
    public async Task<Promotion> CreateAsync(CreatePromotion input, CancellationToken ct = default)
    {
        if (await repository.GetByCodeAsync(input.Code, ct) is not null) throw new InvalidOperationException("Promotion code already exists.");
        var promotion = ToPromotion(Guid.NewGuid(), input); await repository.SaveAsync(promotion, ct); return promotion;
    }
    public async Task<Promotion?> UpdateAsync(string code, UpdatePromotion input, int expectedVersion, CancellationToken ct = default)
    {
        var promotion = await repository.GetByCodeAsync(code, ct); if (promotion is null) return null;
        if (promotion.Version != expectedVersion) throw new InvalidOperationException("Promotion version does not match If-Match.");
        promotion.Update(input.DiscountType, input.Value, input.MinimumSpend, input.Currency, input.StartsAt, input.EndsAt, input.UsageLimit, input.PerCustomerLimit, input.ProductIds, input.Categories, input.CustomerIds, input.Priority, input.Stackable);
        await repository.SaveAsync(promotion, ct); return promotion;
    }
    public async Task<Promotion?> SetActiveAsync(string code, bool active, int? expectedVersion = null, CancellationToken ct = default)
    {
        var promotion = await repository.GetByCodeAsync(code, ct); if (promotion is null) return null;
        if (expectedVersion is not null && promotion.Version != expectedVersion) throw new InvalidOperationException("Promotion version does not match If-Match.");
        if (active) promotion.Activate(); else promotion.Deactivate(); await repository.SaveAsync(promotion, ct); return promotion;
    }
    public async Task<PromotionEvaluation> EvaluateAsync(PromotionEvaluationInput input, CancellationToken ct = default)
    {
        var codes = input.Codes.Select(Promotion.NormalizeCode).Distinct().ToArray();
        var found = await repository.GetByCodesAsync(codes, ct); var byCode = found.ToDictionary(x => x.Code, StringComparer.OrdinalIgnoreCase);
        var subtotal = new Money(input.Subtotal, new Currency(input.Currency)); var candidates = new List<PromotionCandidate>();
        foreach (var code in codes)
        {
            if (!byCode.TryGetValue(code, out var promotion)) { candidates.Add(new PromotionCandidate(code, null, null, 0m, false, "invalid-code", false)); continue; }
            var usage = await repository.GetActiveUsageAsync(promotion.Id, ct);
            if (!promotion.IsCurrentlyEligible(input.CustomerId, input.Lines.Select(x => x.ProductId), input.Lines.SelectMany(x => x.Categories), subtotal, input.EvaluatedAtUtc, usage, out var reason)) { candidates.Add(new PromotionCandidate(code, promotion.Id, promotion.Version, 0m, false, reason, promotion.DiscountType == DiscountType.FreeShipping)); continue; }
            var applicableSubtotal = promotion.ProductIds.Count == 0 && promotion.Categories.Count == 0
                ? subtotal.Amount
                : input.Lines.Where(line => (promotion.ProductIds.Count == 0 || promotion.ProductIds.Contains(line.ProductId)) && (promotion.Categories.Count == 0 || promotion.Categories.Overlaps(line.Categories))).Sum(line => line.LineSubtotal);
            candidates.Add(new PromotionCandidate(code, promotion.Id, promotion.Version, promotion.CalculateDiscount(new Money(applicableSubtotal, subtotal.Currency), input.EvaluatedAtUtc, usage).Amount, true, null, promotion.DiscountType == DiscountType.FreeShipping, promotion.Priority, promotion.Stackable));
        }
        var selected = candidates.Where(x => x.Eligible).OrderByDescending(x => x.Priority).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
        var firstNonStackable = selected.FirstOrDefault(x => !x.Stackable);
        if (firstNonStackable is not null) selected = selected.Where(x => x.Priority >= firstNonStackable.Priority && x.Stackable || x.Code == firstNonStackable.Code).ToList();
        var remaining = subtotal.Amount; var applied = new List<PromotionCandidate>(); var freeShipping = false;
        foreach (var candidate in selected)
        {
            if (candidate.FreeShipping) { freeShipping = true; applied.Add(candidate); continue; }
            var discount = Math.Min(remaining, candidate.Discount); remaining -= discount; applied.Add(candidate with { Discount = discount });
        }
        return new PromotionEvaluation(input.Currency, input.EvaluatedAtUtc, subtotal.Amount, applied.Sum(x => x.Discount), remaining, freeShipping, candidates, applied);
    }
    public async Task<RedemptionAttempt> ReserveAsync(PromotionReservationRequest request, CancellationToken ct = default)
    {
        var result = await EvaluateAsync(request.Input, ct); var selected = result.Applied.Where(x => x.PromotionId is not null).ToArray();
        if (result.Candidates.FirstOrDefault(x => !x.Eligible) is { } rejected)
        {
            if (rejected.RejectionReason is not ("usage-exhausted" or "customer-usage-exhausted"))
                return new RedemptionAttempt(false, false, rejected.RejectionReason);
            var existingPromotion = await repository.GetByCodeAsync(rejected.Code, ct);
            return existingPromotion is null
                ? new RedemptionAttempt(false, false, rejected.RejectionReason)
                : await repository.ReserveAsync(existingPromotion, request.Input.CustomerId ?? throw new ArgumentException("Customer is required."), request.OrderId, request.Input.EvaluatedAtUtc, ct);
        }
        foreach (var candidate in selected)
        {
            var promotion = await repository.GetByCodeAsync(candidate.Code, ct) ?? throw new InvalidOperationException("Promotion disappeared during reservation.");
            var attempt = await repository.ReserveAsync(promotion, request.Input.CustomerId ?? throw new ArgumentException("Customer is required."), request.OrderId, request.Input.EvaluatedAtUtc, ct);
            if (!attempt.Succeeded)
            {
                foreach (var reserved in selected.TakeWhile(x => x.Code != candidate.Code)) await repository.TransitionRedemptionAsync(reserved.PromotionId!.Value, request.Input.CustomerId!.Value, request.OrderId, PromotionRedemptionStatus.Released, request.Input.EvaluatedAtUtc, ct);
                return attempt;
            }
        }
        return new RedemptionAttempt(true, false);
    }
    public async Task<bool> TransitionAsync(Guid promotionId, Guid customerId, Guid orderId, PromotionRedemptionStatus status, CancellationToken ct = default) => await repository.TransitionRedemptionAsync(promotionId, customerId, orderId, status, DateTimeOffset.UtcNow, ct);
    public async Task<DiscountResult> EvaluateAsync(string code, decimal subtotal, string currency, DateTimeOffset now, CancellationToken ct = default)
    {
        var evaluation = await EvaluateAsync(new PromotionEvaluationInput(null, [new PromotionLine(Guid.Empty, subtotal, [])], subtotal, currency, now, [code]), ct);
        var candidate = evaluation.Candidates.Single(); return new DiscountResult(candidate.Code, evaluation.DiscountTotal, evaluation.PayableSubtotal, currency, now, candidate.Eligible && evaluation.Applied.Any(x => x.Code == candidate.Code), candidate.PromotionId, candidate.PromotionVersion, candidate.RejectionReason);
    }
    public async Task<bool> RedeemAsync(string code, Guid customerId, Guid orderId, CancellationToken ct = default) => (await ReserveAsync(new PromotionReservationRequest(orderId, new PromotionEvaluationInput(customerId, [new PromotionLine(Guid.Empty, 0, [])], 0, "USD", DateTimeOffset.UtcNow, [code])), ct)).Succeeded;
    private static Promotion ToPromotion(Guid id, CreatePromotion input) => new(id, input.Code, input.DiscountType, input.Value, input.MinimumSpend, input.Currency, input.StartsAt, input.EndsAt, input.UsageLimit, input.PerCustomerLimit, input.ProductIds, input.Categories, input.CustomerIds, input.Priority, input.Stackable);
}

public sealed record CreatePromotion(string Code, DiscountType DiscountType, decimal Value, decimal MinimumSpend, string Currency, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int? UsageLimit = null, int? PerCustomerLimit = null, IReadOnlyCollection<Guid>? ProductIds = null, IReadOnlyCollection<string>? Categories = null, IReadOnlyCollection<Guid>? CustomerIds = null, int Priority = 0, bool Stackable = true);
public sealed record UpdatePromotion(DiscountType DiscountType, decimal Value, decimal MinimumSpend, string Currency, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int? UsageLimit, int? PerCustomerLimit, IReadOnlyCollection<Guid>? ProductIds, IReadOnlyCollection<string>? Categories, IReadOnlyCollection<Guid>? CustomerIds, int Priority, bool Stackable);
public sealed record PromotionLine(Guid ProductId, decimal LineSubtotal, IReadOnlyCollection<string> Categories);
public sealed record PromotionEvaluationInput(Guid? CustomerId, IReadOnlyCollection<PromotionLine> Lines, decimal Subtotal, string Currency, DateTimeOffset EvaluatedAtUtc, IReadOnlyCollection<string> Codes);
public sealed record PromotionCandidate(string Code, Guid? PromotionId, int? PromotionVersion, decimal Discount, bool Eligible, string? RejectionReason, bool FreeShipping, int Priority = 0, bool Stackable = true);
public sealed record PromotionEvaluation(string Currency, DateTimeOffset CalculationTimeUtc, decimal Subtotal, decimal DiscountTotal, decimal PayableSubtotal, bool FreeShipping, IReadOnlyCollection<PromotionCandidate> Candidates, IReadOnlyCollection<PromotionCandidate> Applied);
public sealed record PromotionReservationRequest(Guid OrderId, PromotionEvaluationInput Input);
public sealed record DiscountResult(string Code, decimal Discount, decimal Total, string Currency, DateTimeOffset CalculationTimeUtc, bool Applied, Guid? PromotionId = null, int? PromotionVersion = null, string? RejectionReason = null);
