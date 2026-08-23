using System.ComponentModel.DataAnnotations;

namespace ESoft.Promotions.API.Contracts.V1;

public sealed record CreatePromotionRequest(
    [property: Required, StringLength(50)] string Code,
    [property: Required, StringLength(30)] string DiscountType,
    [property: Range(0.01, double.MaxValue)] decimal Value,
    [property: Range(0, double.MaxValue)] decimal MinimumSpend,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Currency = "USD");

public sealed record PromotionResponse(
    Guid Id,
    string Code,
    string DiscountType,
    decimal Value,
    decimal MinimumSpend,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Currency,
    bool IsActive = true,
    int Version = 1);

public sealed record EvaluatePromotionRequest(
    [property: Required, StringLength(50)] string Code,
    [property: Range(0, double.MaxValue)] decimal Subtotal,
    string Currency = "USD",
    DateTimeOffset? CalculationTimeUtc = null);

public sealed record PromotionEvaluationResponse(
    string Code,
    decimal Discount,
    decimal Total,
    bool Applied,
    string Currency,
    DateTimeOffset CalculationTimeUtc,
    Guid? PromotionId = null,
    int? PromotionVersion = null);
