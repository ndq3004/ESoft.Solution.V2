using MediatR;

namespace ESoft.Orders.Application;

public sealed record CreateOrderCommand(
    Guid CustomerId,
    string ShipToAddress,
    IReadOnlyCollection<RequestedOrderLine> Lines,
    string IdempotencyKey,
    Guid? ActorId = null,
    string ActorType = "Customer") : IRequest<CreateOrderResult>;

public sealed record CreateOrderResult(Guid OrderId, decimal TotalAmount);
public sealed record RequestedOrderLine(Guid ProductId, Guid? VariantId, int Quantity);
