using System.ComponentModel.DataAnnotations;

namespace ESoft.Orders.API.Contracts.V1;

public sealed class CheckoutRequest
{
    [EmailAddress, Required] public string ContactEmail { get; init; } = string.Empty;
    [Required, StringLength(200)] public string ContactName { get; init; } = string.Empty;
    [StringLength(500)] public string? ShippingAddress { get; init; }
    [StringLength(500)] public string? BillingAddress { get; init; }
    public Guid? SavedShippingAddressId { get; init; }
    public Guid? SavedBillingAddressId { get; init; }
    [Required, StringLength(50)] public string ShippingMethod { get; init; } = "Standard";
    [Required, StringLength(100)] public string PaymentMethod { get; init; } = "DemoCard";
    public IReadOnlyCollection<string> PromotionCodes { get; init; } = [];
}

public sealed record CheckoutPreviewResponse(
    IReadOnlyCollection<CheckoutPreviewLineResponse> Lines, decimal Subtotal, decimal DiscountTotal,
    decimal TaxTotal, decimal ShippingTotal, decimal Total, string Currency, DateTimeOffset CalculatedAtUtc,
    IReadOnlyCollection<PromotionRejectionResponse>? PromotionRejections = null,
    IReadOnlyCollection<AppliedPromotionResponse>? AppliedPromotions = null);

public sealed record CheckoutPreviewLineResponse(Guid ProductId, Guid VariantId, string Sku,
    string DisplayName, int Quantity, decimal UnitPrice, decimal Discount, decimal LineTotal, string Currency, Guid PriceVersion);
public sealed record PromotionRejectionResponse(string Code, string Reason);
public sealed record AppliedPromotionResponse(Guid PromotionId, string Code, int PromotionVersion, decimal Discount, bool FreeShipping);
