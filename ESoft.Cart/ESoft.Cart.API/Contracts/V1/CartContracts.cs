using System.ComponentModel.DataAnnotations;

namespace ESoft.Cart.API.Contracts.V1;

public sealed class SetCartItemRequest
{
    public Guid ProductId { get; init; }
    [Range(1, 1000)] public int Quantity { get; init; }
    public Guid? VariantId { get; init; }
}

public sealed record CartItemResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    Guid? VariantId = null,
    string? Sku = null,
    string? Currency = null,
    Guid? PriceVersion = null,
    DateTimeOffset? QuotedAtUtc = null,
    bool PriceChanged = false,
    bool ProductStatusChanged = false,
    bool StockChanged = false);

public sealed record CartResponse(
    Guid CustomerId,
    IReadOnlyCollection<CartItemResponse> Items,
    decimal Subtotal,
    string? Currency = null);

public sealed record CheckoutSnapshotResponse(
    Guid CustomerId,
    IReadOnlyCollection<CheckoutSnapshotLineResponse> Items,
    decimal Subtotal,
    string? Currency,
    DateTimeOffset ValidatedAtUtc);

public sealed record CheckoutSnapshotLineResponse(
    Guid ProductId,
    Guid VariantId,
    string Sku,
    string ProductName,
    decimal UnitPrice,
    string Currency,
    Guid PriceVersion,
    int Quantity,
    bool PriceChanged,
    bool ProductStatusChanged);
