using ESoft.Cart.Domain;

namespace ESoft.Cart.Application;

public sealed class CartService(ICartRepository repository)
{
    public async Task<ShoppingCart> GetAsync(Guid customerId, CancellationToken cancellationToken = default) =>
        await repository.GetAsync(customerId, cancellationToken) ?? new ShoppingCart(customerId);

    public async Task<ShoppingCart> SetItemAsync(Guid customerId, CartItemInput input, CancellationToken cancellationToken = default)
    {
        var cart = await GetAsync(customerId, cancellationToken);
        cart.SetItem(input.ProductId, input.ProductName, input.UnitPrice, input.Quantity);
        await repository.SaveAsync(cart, cancellationToken);
        return cart;
    }

    public async Task<ShoppingCart> RemoveItemAsync(Guid customerId, Guid productId, CancellationToken cancellationToken = default)
    {
        var cart = await GetAsync(customerId, cancellationToken);
        cart.RemoveItem(productId);
        await repository.SaveAsync(cart, cancellationToken);
        return cart;
    }
}

public sealed record CartItemInput(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity);
