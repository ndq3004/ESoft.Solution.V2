using ESoft.Contracts;
using MediatR;

namespace ESoft.Inventory.Worker.Application;

public sealed record ReserveInventoryCommand(Guid OrderId, IReadOnlyCollection<OrderLine> Lines) : IRequest;
