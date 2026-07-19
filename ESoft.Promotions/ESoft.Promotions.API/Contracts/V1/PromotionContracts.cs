namespace ESoft.Promotions.API.Contracts.V1;

public sealed record CreatePromotionRequest(
    string Code,
    string DiscountType,
    decimal Value,
    decimal MinimumSpend,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

public sealed record PromotionResponse(
    Guid Id,
    string Code,
    string DiscountType,
    decimal Value,
    decimal MinimumSpend,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

public sealed record EvaluatePromotionRequest(
    string Code,
    decimal Subtotal);

public sealed record PromotionEvaluationResponse(
    string Code,
    decimal Discount,
    decimal Total,
    bool Applied);
