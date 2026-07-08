using ESoft.Inventory.Worker.Domain;
using MediatR;

namespace ESoft.Inventory.Worker.Application;

public sealed class ReserveInventoryHandler(
    IInventoryRepository inventoryRepository,
    ILogger<ReserveInventoryHandler> logger) : IRequestHandler<ReserveInventoryCommand>
{
    public async Task Handle(ReserveInventoryCommand request, CancellationToken cancellationToken)
    {
        await inventoryRepository.ReserveAsync(request.OrderId, request.Lines, cancellationToken);
        logger.LogInformation("Reserved inventory for order {OrderId}.", request.OrderId);
    }
}
