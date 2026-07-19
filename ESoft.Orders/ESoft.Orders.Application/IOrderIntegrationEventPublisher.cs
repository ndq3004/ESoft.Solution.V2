using ESoft.Orders.Domain;

namespace ESoft.Orders.Application;

public interface IOrderIntegrationEventPublisher
{
    Task PublishSubmittedAsync(Order order, CancellationToken cancellationToken);

    Task PublishCancelledAsync(Guid orderId, CancellationToken cancellationToken);
}
