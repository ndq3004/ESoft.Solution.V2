using MediatR;

namespace ESoft.Shippings.Worker.Application;

public sealed record ShipOrderCommand(Guid OrderId, string ShipToAddress) : IRequest<ShipOrderResult>;

public sealed record ShipOrderResult(Guid ShipmentId);
