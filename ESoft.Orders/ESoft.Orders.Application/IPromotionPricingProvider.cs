namespace ESoft.Orders.Application;

public sealed record PromotionPricingLine(Guid ProductId, decimal LineSubtotal, IReadOnlyCollection<string> Categories);
public sealed record PromotionPricingRequest(Guid CustomerId, Guid OrderId, IReadOnlyCollection<PromotionPricingLine> Lines, decimal Subtotal, string Currency, DateTimeOffset EvaluatedAtUtc, IReadOnlyCollection<string> Codes);
public sealed record AppliedPromotionPricing(Guid PromotionId, string Code, int PromotionVersion, decimal Discount, bool FreeShipping);
public sealed record PromotionPricingResult(decimal DiscountTotal, bool FreeShipping, IReadOnlyCollection<AppliedPromotionPricing> Applied, IReadOnlyCollection<PromotionRejection> Rejections);
public sealed record PromotionRejection(string Code, string Reason);

public interface IPromotionPricingProvider
{
    Task<PromotionPricingResult> EvaluateAsync(PromotionPricingRequest request, CancellationToken cancellationToken = default);
    Task ReserveAsync(PromotionPricingRequest request, CancellationToken cancellationToken = default);
    Task ConsumeAsync(Guid promotionId, Guid customerId, Guid orderId, CancellationToken cancellationToken = default);
    Task ReleaseAsync(Guid promotionId, Guid customerId, Guid orderId, CancellationToken cancellationToken = default);
}
