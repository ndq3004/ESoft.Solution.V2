namespace ESoft.Cart.API.Contracts.V1;

public sealed record SetCartItemRequest(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);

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
