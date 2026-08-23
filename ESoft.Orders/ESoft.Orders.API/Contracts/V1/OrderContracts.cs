using System.ComponentModel.DataAnnotations;

namespace ESoft.Orders.API.Contracts.V1;

public sealed record CustomerOrderSummaryResponse(Guid OrderId, string Status, decimal TotalAmount, string Currency, DateTimeOffset SubmittedAtUtc);
public sealed record CustomerOrderHistoryResponse(IReadOnlyCollection<CustomerOrderSummaryResponse> Items, int Page, int PageSize, int TotalCount);

public sealed record CreateOrderRequest(
    Guid CustomerId,
    [property: Required, StringLength(500)] string ShipToAddress,
    [property: Required, MinLength(1)] IReadOnlyCollection<CreateOrderLineRequest> Lines);

public sealed record CreateOrderLineRequest(
    Guid ProductId,
    [property: Range(1, 1000)] int Quantity,
    [property: Range(0.01, double.MaxValue)] decimal UnitPrice,
    Guid? VariantId = null,
    string? Sku = null,
    string? DisplayName = null,
    string Currency = "USD",
    [property: Range(0, double.MaxValue)] decimal Discount = 0,
    [property: Range(0, double.MaxValue)] decimal Tax = 0);

public sealed record CreateOrderResponse(
    Guid OrderId,
    decimal TotalAmount,
    string Status);

public sealed record OrderProcessingResponse(
    Guid OrderId,
    string Status,
    string Message,
    Guid? CustomerId = null,
    string? ShipToAddress = null,
    IReadOnlyCollection<OrderLineSnapshotResponse>? Lines = null,
    decimal? Subtotal = null,
    decimal? DiscountTotal = null,
    decimal? TaxTotal = null,
    decimal? TotalAmount = null,
    string? Currency = null,
    DateTimeOffset? SubmittedAtUtc = null);

public sealed record OrderLineSnapshotResponse(
    Guid ProductId,
    Guid? VariantId,
    string Sku,
    string DisplayName,
    int Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal Tax,
    decimal LineTotal,
    string Currency,
    Guid? PriceVersion = null,
    DateTimeOffset? PriceCalculatedAtUtc = null);
