namespace ESoft.Orders.API.Contracts.V1;

public sealed record CreateOrderRequest(
    Guid CustomerId,
    string ShipToAddress,
    IReadOnlyCollection<CreateOrderLineRequest> Lines);

public sealed record CreateOrderLineRequest(
    Guid ProductId,
    int Quantity,
    decimal UnitPrice);

public sealed record CreateOrderResponse(
    Guid OrderId,
    decimal TotalAmount,
    string Status);

public sealed record OrderProcessingResponse(
    Guid OrderId,
    string Status,
    string Message);
