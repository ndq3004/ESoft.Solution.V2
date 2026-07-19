using ESoft.Inventory.Worker.Domain;
using MediatR;

namespace ESoft.Inventory.Worker.Application;

public sealed record ReserveInventoryCommand(
    Guid OrderId,
    IReadOnlyCollection<InventoryReservationLine> Lines) : IRequest;
