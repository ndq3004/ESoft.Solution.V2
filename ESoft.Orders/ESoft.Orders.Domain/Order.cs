namespace ESoft.Orders.Domain;

public sealed class Order
{
    private readonly List<OrderLine> _lines = [];
    private readonly List<OrderStatusHistory> _statusHistory = [];
    private readonly List<AppliedPromotionSnapshot> _appliedPromotions = [];
    private Order() { }

    private Order(Guid id, Guid customerId, string shipToAddress, IEnumerable<OrderLine> lines, OrderCheckoutSnapshot? checkout, IEnumerable<AppliedPromotionSnapshot>? promotions)
    {
        Id = id;
        CustomerId = customerId;
        ShipToAddress = shipToAddress;
        ContactEmail = checkout?.ContactEmail ?? string.Empty;
        ContactName = checkout?.ContactName ?? string.Empty;
        BillingAddress = checkout?.BillingAddress ?? shipToAddress;
        ShippingMethod = checkout?.ShippingMethod ?? "Standard";
        PaymentMethod = checkout?.PaymentMethod ?? "Unspecified";
        ShippingTotal = checkout?.ShippingTotal ?? 0m;
        CalculatedAtUtc = checkout?.CalculatedAtUtc ?? DateTimeOffset.UtcNow;
        Status = OrderStatus.Submitted;
        SubmittedAtUtc = UpdatedAtUtc = DateTimeOffset.UtcNow;
        _lines.AddRange(lines);
        _appliedPromotions.AddRange(promotions ?? []);
        foreach (var promotion in _appliedPromotions) promotion.OrderId = id;
        Currency = _lines.Select(x => x.Currency).Distinct(StringComparer.OrdinalIgnoreCase).Single();
        _statusHistory.Add(OrderStatusHistory.Create(id, Status, SubmittedAtUtc));
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string ShipToAddress { get; private set; } = null!;
    public string ContactEmail { get; private set; } = string.Empty;
    public string ContactName { get; private set; } = string.Empty;
    public string BillingAddress { get; private set; } = string.Empty;
    public string ShippingMethod { get; private set; } = string.Empty;
    public string PaymentMethod { get; private set; } = string.Empty;
    public decimal ShippingTotal { get; private set; }
    public DateTimeOffset CalculatedAtUtc { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string Currency { get; private set; } = null!;
    public long ConcurrencyVersion { get; private set; } = 1;
    public IReadOnlyCollection<OrderLine> Lines => _lines;
    public IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory;
    public IReadOnlyCollection<AppliedPromotionSnapshot> AppliedPromotions => _appliedPromotions;
    public decimal Subtotal => _lines.Sum(line => line.Quantity * line.UnitPrice);
    public decimal DiscountTotal => _lines.Sum(line => line.Discount);
    public decimal TaxTotal => _lines.Sum(line => line.Tax);
    public decimal TotalAmount => _lines.Sum(line => line.LineTotal) + ShippingTotal;

    public static Order Submit(Guid customerId, string shipToAddress, IEnumerable<OrderLine> lines, OrderCheckoutSnapshot? checkout = null, IEnumerable<AppliedPromotionSnapshot>? promotions = null, Guid? id = null)
    {
        var orderLines = lines.ToArray();
        if (customerId == Guid.Empty) throw new ArgumentException("Customer id is required.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(shipToAddress)) throw new ArgumentException("Shipping address is required.", nameof(shipToAddress));
        if (orderLines.Length == 0) throw new ArgumentException("Order must contain at least one line.", nameof(lines));
        if (orderLines.Any(line => line.ProductId == Guid.Empty || line.Quantity <= 0 || line.UnitPrice < 0 || line.Discount < 0 || line.Tax < 0))
            throw new ArgumentException("Order lines contain invalid product, quantity or monetary values.", nameof(lines));
        if (orderLines.Select(x => x.Currency).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 1)
            throw new ArgumentException("All order lines must use the same currency.", nameof(lines));
        return new Order(id ?? Guid.NewGuid(), customerId, shipToAddress.Trim(), orderLines, checkout, promotions);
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

public sealed record OrderCheckoutSnapshot(
    string ContactEmail,
    string ContactName,
    string BillingAddress,
    string ShippingMethod,
    string PaymentMethod,
    decimal ShippingTotal,
    DateTimeOffset CalculatedAtUtc);

public sealed record AppliedPromotionSnapshot(Guid PromotionId, string Code, int PromotionVersion, decimal DiscountAmount, string Currency, DateTimeOffset CalculatedAtUtc)
{ public Guid Id { get; set; } = Guid.NewGuid(); public Guid OrderId { get; set; } }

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
