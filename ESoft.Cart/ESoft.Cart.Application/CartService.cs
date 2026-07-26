using ESoft.Cart.Domain;

namespace ESoft.Cart.Application;

public sealed class CartService(ICartRepository repository, ICartProductQuoteProvider quoteProvider)
{
    public async Task<ShoppingCart> GetAsync(Guid customerId, CancellationToken cancellationToken = default) =>
        await repository.GetAsync(customerId, cancellationToken) ?? new ShoppingCart(customerId);

    public async Task<ShoppingCart> SetItemAsync(Guid customerId, CartItemInput input, CancellationToken cancellationToken = default)
    {
        var cart = await GetAsync(customerId, cancellationToken);
        var quote = await quoteProvider.GetAsync(
            input.ProductId,
            input.VariantId,
            DateTimeOffset.UtcNow,
            cancellationToken);
        cart.SetItem(
            quote.ProductId,
            quote.VariantId,
            quote.Sku,
            quote.DisplayName,
            quote.UnitPrice,
            quote.Currency,
            quote.PriceVersion,
            quote.CalculatedAtUtc,
            input.Quantity);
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

public sealed record CartItemInput(Guid ProductId, Guid? VariantId, int Quantity);
