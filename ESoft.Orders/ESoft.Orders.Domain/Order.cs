namespace ESoft.Orders.Domain;

public sealed class Order
{
    private readonly List<OrderLine> _lines = [];
    private readonly List<OrderStatusHistory> _statusHistory = [];
    private Order() { }

    private Order(Guid id, Guid customerId, string shipToAddress, IEnumerable<OrderLine> lines)
    {
        Id = id;
        CustomerId = customerId;
        ShipToAddress = shipToAddress;
        Status = OrderStatus.Submitted;
        SubmittedAtUtc = UpdatedAtUtc = DateTimeOffset.UtcNow;
        _lines.AddRange(lines);
        Currency = _lines.Select(x => x.Currency).Distinct(StringComparer.OrdinalIgnoreCase).Single();
        _statusHistory.Add(OrderStatusHistory.Create(id, Status, SubmittedAtUtc));
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string ShipToAddress { get; private set; } = null!;
    public OrderStatus Status { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string Currency { get; private set; } = null!;
    public long ConcurrencyVersion { get; private set; } = 1;
    public IReadOnlyCollection<OrderLine> Lines => _lines;
    public IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory;
    public decimal Subtotal => _lines.Sum(line => line.Quantity * line.UnitPrice);
    public decimal DiscountTotal => _lines.Sum(line => line.Discount);
    public decimal TaxTotal => _lines.Sum(line => line.Tax);
    public decimal TotalAmount => _lines.Sum(line => line.LineTotal);

    public static Order Submit(Guid customerId, string shipToAddress, IEnumerable<OrderLine> lines)
    {
        var orderLines = lines.ToArray();
        if (customerId == Guid.Empty) throw new ArgumentException("Customer id is required.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(shipToAddress)) throw new ArgumentException("Shipping address is required.", nameof(shipToAddress));
        if (orderLines.Length == 0) throw new ArgumentException("Order must contain at least one line.", nameof(lines));
        if (orderLines.Any(line => line.ProductId == Guid.Empty || line.Quantity <= 0 || line.UnitPrice < 0 || line.Discount < 0 || line.Tax < 0))
            throw new ArgumentException("Order lines contain invalid product, quantity or monetary values.", nameof(lines));
        if (orderLines.Select(x => x.Currency).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 1)
            throw new ArgumentException("All order lines must use the same currency.", nameof(lines));
        return new Order(Guid.NewGuid(), customerId, shipToAddress.Trim(), orderLines);
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Cancelled) return;
        Status = OrderStatus.Cancelled;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        ConcurrencyVersion++;
        _statusHistory.Add(OrderStatusHistory.Create(Id, Status, UpdatedAtUtc));
    }
}

public sealed class OrderStatusHistory
{
    private OrderStatusHistory() { }
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    internal static OrderStatusHistory Create(Guid orderId, OrderStatus status, DateTimeOffset occurredAtUtc) =>
        new() { Id = Guid.NewGuid(), OrderId = orderId, Status = status, OccurredAtUtc = occurredAtUtc };
}
