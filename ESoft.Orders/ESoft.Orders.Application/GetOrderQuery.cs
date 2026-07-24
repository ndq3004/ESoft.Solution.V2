using ESoft.Orders.Domain;
using MediatR;

namespace ESoft.Orders.Application;

public sealed record GetOrderQuery(Guid OrderId) : IRequest<Order?>;

public sealed class GetOrderQueryHandler(IOrderRepository repository) : IRequestHandler<GetOrderQuery, Order?>
{
    public Task<Order?> Handle(GetOrderQuery request, CancellationToken cancellationToken) =>
        repository.GetAsync(request.OrderId, cancellationToken);
}
