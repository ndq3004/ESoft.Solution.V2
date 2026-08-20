namespace ESoft.Cart.Domain;

public sealed class ShoppingCart
{
    private readonly List<CartItem> _items = [];

    public ShoppingCart(Guid customerId)
    {
        if (customerId == Guid.Empty) throw new ArgumentException("Customer ID is required.", nameof(customerId));
        CustomerId = customerId;
    }

    public Guid CustomerId { get; }
    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();
    public decimal Subtotal => _items.Sum(item => item.UnitPrice * item.Quantity);
    public string? Currency => _items.Select(x => x.Currency).Distinct(StringComparer.Ordinal).SingleOrDefault();

    public void SetItem(Guid productId, Guid variantId, string sku, string productName,
        decimal unitPrice, string currency, Guid priceVersion, DateTimeOffset quotedAtUtc, int quantity)
    {
        if (productId == Guid.Empty) throw new ArgumentException("Product ID is required.", nameof(productId));
        if (string.IsNullOrWhiteSpace(productName)) throw new ArgumentException("Product name is required.", nameof(productName));
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (_items.Any() && !_items.All(x => StringComparer.Ordinal.Equals(x.Currency, currency)))
            throw new InvalidOperationException("Cart items must use the same currency.");

        _items.RemoveAll(item => item.VariantId == variantId);
        _items.Add(new CartItem(productId, variantId, sku, productName.Trim(), unitPrice,
            currency.ToUpperInvariant(), priceVersion, quotedAtUtc, quantity));
    }

    public void RemoveItem(Guid variantId) => _items.RemoveAll(item => item.VariantId == variantId);
}

public sealed record CartItem(
    Guid ProductId,
    Guid VariantId,
    string Sku,
    string ProductName,
    decimal UnitPrice,
    string Currency,
    Guid PriceVersion,
    DateTimeOffset QuotedAtUtc,
    int Quantity);

public interface ICartRepository
{
    Task<ShoppingCart?> GetAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task SaveAsync(ShoppingCart cart, CancellationToken cancellationToken = default);
}
