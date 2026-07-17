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

    public void SetItem(Guid productId, string productName, decimal unitPrice, int quantity)
    {
        if (productId == Guid.Empty) throw new ArgumentException("Product ID is required.", nameof(productId));
        if (string.IsNullOrWhiteSpace(productName)) throw new ArgumentException("Product name is required.", nameof(productName));
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));

        _items.RemoveAll(item => item.ProductId == productId);
        _items.Add(new CartItem(productId, productName.Trim(), unitPrice, quantity));
    }

    public void RemoveItem(Guid productId) => _items.RemoveAll(item => item.ProductId == productId);
}

public sealed record CartItem(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity);

public interface ICartRepository
{
    Task<ShoppingCart?> GetAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task SaveAsync(ShoppingCart cart, CancellationToken cancellationToken = default);
}
