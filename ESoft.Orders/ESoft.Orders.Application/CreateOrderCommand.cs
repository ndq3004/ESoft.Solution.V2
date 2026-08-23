using MediatR;
using ESoft.Orders.Domain;

namespace ESoft.Orders.Application;

public sealed record CreateOrderCommand(
    Guid CustomerId,
    string ShipToAddress,
    IReadOnlyCollection<RequestedOrderLine> Lines,
    string IdempotencyKey,
    Guid? ActorId = null,
    string ActorType = "Customer",
    OrderCheckoutSnapshot? Checkout = null,
    IReadOnlyCollection<string>? PromotionCodes = null) : IRequest<CreateOrderResult>;

public sealed record CreateOrderResult(Guid OrderId, decimal TotalAmount);
public sealed record RequestedOrderLine(Guid ProductId, Guid? VariantId, int Quantity);
