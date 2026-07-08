using ESoft.Contracts;

namespace ESoft.Orders.Domain;

public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    private Order(Guid id, Guid customerId, string shipToAddress, IEnumerable<OrderLine> lines)
    {
        Id = id;
        CustomerId = customerId;
        ShipToAddress = shipToAddress;
        Status = OrderStatus.Submitted;
        _lines.AddRange(lines);
    }

    public Guid Id { get; }

    public Guid CustomerId { get; }

    public string ShipToAddress { get; }

    public OrderStatus Status { get; private set; }

    public IReadOnlyCollection<OrderLine> Lines => _lines;

    public decimal TotalAmount => _lines.Sum(line => line.Quantity * line.UnitPrice);

    public static Order Submit(Guid customerId, string shipToAddress, IEnumerable<OrderLine> lines)
    {
        var orderLines = lines.ToArray();

        if (customerId == Guid.Empty)
        {
            throw new ArgumentException("Customer id is required.", nameof(customerId));
        }

        if (string.IsNullOrWhiteSpace(shipToAddress))
        {
            throw new ArgumentException("Shipping address is required.", nameof(shipToAddress));
        }

        if (orderLines.Length == 0)
        {
            throw new ArgumentException("Order must contain at least one line.", nameof(lines));
        }

        if (orderLines.Any(line => line.ProductId == Guid.Empty || line.Quantity <= 0 || line.UnitPrice < 0))
        {
            throw new ArgumentException("Order lines must contain a product, positive quantity, and non-negative price.", nameof(lines));
        }

        return new Order(Guid.NewGuid(), customerId, shipToAddress, orderLines);
    }

    public void Cancel() => Status = OrderStatus.Cancelled;
}
