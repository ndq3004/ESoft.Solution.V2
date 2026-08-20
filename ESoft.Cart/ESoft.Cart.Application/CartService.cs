using ESoft.Cart.Domain;

namespace ESoft.Cart.Application;

public sealed class CartService(ICartRepository repository, ICartProductQuoteProvider quoteProvider)
{
    public async Task<ShoppingCart> GetAsync(Guid customerId, CancellationToken cancellationToken = default) =>
        await repository.GetAsync(customerId, cancellationToken) ?? new ShoppingCart(customerId);

    public async Task<ShoppingCart> SetItemAsync(Guid customerId, CartItemInput input, CancellationToken cancellationToken = default)
    {
        var cart = await GetAsync(customerId, cancellationToken);
        await SetItemAsync(cart, input, cancellationToken);
        await repository.SaveAsync(cart, cancellationToken);
        return cart;
    }

    public async Task SetItemAsync(ShoppingCart cart, CartItemInput input, CancellationToken cancellationToken = default)
    {
        var quote = await quoteProvider.GetAsync(input.ProductId, input.VariantId, DateTimeOffset.UtcNow, cancellationToken);
        cart.SetItem(quote.ProductId, quote.VariantId, quote.Sku, quote.DisplayName, quote.UnitPrice,
            quote.Currency, quote.PriceVersion, quote.CalculatedAtUtc, input.Quantity);
    }

    public async Task<RevalidatedCart> GetValidatedAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var cart = await GetAsync(customerId, cancellationToken);
        var result = await RevalidateAsync(cart, cancellationToken);
        await repository.SaveAsync(result.Cart, cancellationToken);
        return result;
    }

    public async Task<RevalidatedCart> RevalidateAsync(ShoppingCart cart, CancellationToken cancellationToken = default)
    {
        var changes = new Dictionary<Guid, CartLineChange>();
        foreach (var item in cart.Items.ToArray())
        {
            var quote = await quoteProvider.GetAsync(item.ProductId, item.VariantId, DateTimeOffset.UtcNow, cancellationToken);
            changes[item.VariantId] = new CartLineChange(
                item.UnitPrice != quote.UnitPrice || item.PriceVersion != quote.PriceVersion,
                !StringComparer.Ordinal.Equals(item.ProductName, quote.DisplayName));
            cart.SetItem(quote.ProductId, quote.VariantId, quote.Sku, quote.DisplayName, quote.UnitPrice,
                quote.Currency, quote.PriceVersion, quote.CalculatedAtUtc, item.Quantity);
        }
        return new RevalidatedCart(cart, changes);
    }

    public async Task<CartCheckoutSnapshot> CreateCheckoutSnapshotAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var validated = await GetValidatedAsync(customerId, cancellationToken);
        return CartCheckoutSnapshot.From(validated.Cart, validated.Changes);
    }

    public async Task<ShoppingCart> RemoveItemAsync(Guid customerId, Guid variantId, CancellationToken cancellationToken = default)
    {
        var cart = await GetAsync(customerId, cancellationToken);
        cart.RemoveItem(variantId);
        await repository.SaveAsync(cart, cancellationToken);
        return cart;
    }

    public async Task<ShoppingCart> MergeAsync(Guid customerId, ShoppingCart guestCart, CancellationToken cancellationToken = default)
    {
        foreach (var item in guestCart.Items)
            await SetItemAsync(customerId, new CartItemInput(item.ProductId, item.VariantId, item.Quantity), cancellationToken);
        return await GetAsync(customerId, cancellationToken);
    }
}

public sealed record CartItemInput(Guid ProductId, Guid? VariantId, int Quantity);
public sealed record CartLineChange(bool PriceChanged, bool ProductStatusChanged);
public sealed record RevalidatedCart(ShoppingCart Cart, IReadOnlyDictionary<Guid, CartLineChange> Changes);

public sealed record CartCheckoutSnapshot(
    Guid CustomerId,
    IReadOnlyCollection<CartCheckoutLineSnapshot> Items,
    decimal Subtotal,
    string? Currency,
    DateTimeOffset ValidatedAtUtc)
{
    public static CartCheckoutSnapshot From(ShoppingCart cart, IReadOnlyDictionary<Guid, CartLineChange> changes) => new(
        cart.CustomerId,
        cart.Items.Select(item => new CartCheckoutLineSnapshot(item.ProductId, item.VariantId, item.Sku,
            item.ProductName, item.UnitPrice, item.Currency, item.PriceVersion, item.Quantity,
            changes.GetValueOrDefault(item.VariantId)?.PriceChanged ?? false,
            changes.GetValueOrDefault(item.VariantId)?.ProductStatusChanged ?? false)).ToArray(),
        cart.Subtotal,
        cart.Currency,
        DateTimeOffset.UtcNow);
}

public sealed record CartCheckoutLineSnapshot(
    Guid ProductId,
    Guid VariantId,
    string Sku,
    string ProductName,
    decimal UnitPrice,
    string Currency,
    Guid PriceVersion,
    int Quantity,
    bool PriceChanged,
    bool ProductStatusChanged);
