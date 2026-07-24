using System.ComponentModel.DataAnnotations;

namespace ESoft.Orders.API.Contracts.V1;

public sealed record CreateOrderRequest(
    Guid CustomerId,
    [property: Required, StringLength(500)] string ShipToAddress,
    [property: Required, MinLength(1)] IReadOnlyCollection<CreateOrderLineRequest> Lines);

public sealed record CreateOrderLineRequest(
    Guid ProductId,
    [property: Range(1, 1000)] int Quantity,
    [property: Range(0.01, double.MaxValue)] decimal UnitPrice);

public sealed record CreateOrderResponse(
    Guid OrderId,
    decimal TotalAmount,
    string Status);

public sealed record OrderProcessingResponse(
    Guid OrderId,
    string Status,
    string Message);
