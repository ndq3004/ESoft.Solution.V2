using ESoft.Contracts.Common.V1;

namespace ESoft.Contracts.Orders.V1.Events;

public sealed record OrderSubmitted(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    Guid CustomerId,
    string ShipToAddress,
    IReadOnlyCollection<OrderLine> Lines,
    decimal TotalAmount,
    string Currency = "USD",
    MessageActor? Actor = null,
    IReadOnlyCollection<AppliedPromotionSnapshot> Promotions = null!);

public sealed record AppliedPromotionSnapshot(Guid PromotionId, string Code, int PromotionVersion, decimal DiscountAmount, string Currency, DateTimeOffset CalculatedAtUtc);
