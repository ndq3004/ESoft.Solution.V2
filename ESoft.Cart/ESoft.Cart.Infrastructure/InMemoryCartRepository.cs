using System.Collections.Concurrent;
using ESoft.Cart.Domain;

namespace ESoft.Cart.Infrastructure;

public sealed class InMemoryCartRepository : ICartRepository
{
    private readonly ConcurrentDictionary<Guid, ShoppingCart> _carts = new();

    public Task<ShoppingCart?> GetAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        _carts.TryGetValue(customerId, out var cart);
        return Task.FromResult(cart);
    }

    public Task SaveAsync(ShoppingCart cart, CancellationToken cancellationToken = default)
    {
        _carts[cart.CustomerId] = cart;
        return Task.CompletedTask;
    }
}
