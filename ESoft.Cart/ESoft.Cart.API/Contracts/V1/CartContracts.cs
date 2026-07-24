using System.ComponentModel.DataAnnotations;

namespace ESoft.Cart.API.Contracts.V1;

public sealed record SetCartItemRequest(
    Guid ProductId,
    [property: Required, StringLength(200)] string ProductName,
    [property: Range(0.01, double.MaxValue)] decimal UnitPrice,
    [property: Range(1, 1000)] int Quantity);

public sealed record CartItemResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record CartResponse(
    Guid CustomerId,
    IReadOnlyCollection<CartItemResponse> Items,
    decimal Subtotal);
