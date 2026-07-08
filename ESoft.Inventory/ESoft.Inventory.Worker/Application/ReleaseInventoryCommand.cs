using MediatR;

namespace ESoft.Inventory.Worker.Application;

public sealed record ReleaseInventoryCommand(Guid OrderId) : IRequest;
