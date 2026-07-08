using ESoft.Inventory.Worker.Domain;
using MediatR;

namespace ESoft.Inventory.Worker.Application;

public sealed class ReleaseInventoryHandler(
    IInventoryRepository inventoryRepository,
    ILogger<ReleaseInventoryHandler> logger) : IRequestHandler<ReleaseInventoryCommand>
{
    public async Task Handle(ReleaseInventoryCommand request, CancellationToken cancellationToken)
    {
        await inventoryRepository.ReleaseAsync(request.OrderId, cancellationToken);
        logger.LogInformation("Released inventory for order {OrderId}.", request.OrderId);
    }
}
