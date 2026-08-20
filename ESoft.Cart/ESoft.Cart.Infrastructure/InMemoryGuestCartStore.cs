using System.Collections.Concurrent;
using ESoft.Cart.Domain;

namespace ESoft.Cart.Infrastructure;

public sealed class InMemoryGuestCartStore
{
    private readonly ConcurrentDictionary<string, ShoppingCart> _carts = new(StringComparer.Ordinal);
    public ShoppingCart Get(string sessionKey) => _carts.GetOrAdd(sessionKey, _ => new ShoppingCart(Guid.NewGuid()));
    public void Remove(string sessionKey) => _carts.TryRemove(sessionKey, out _);
}
