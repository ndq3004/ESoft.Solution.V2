namespace ESoft.Payments.Service.Domain;

public sealed class Payment
{
    private readonly List<Refund> _refunds = [];
    private readonly List<PaymentStatusHistory> _statusHistory = [];
    private Payment() { }
    public Payment(Guid orderId, Guid customerId, decimal amount, string currency, string provider = "Demo")
    {
        if (amount <= 0) throw new InvalidOperationException("Payment amount must be greater than zero.");
        Id = Guid.NewGuid(); OrderId = orderId; CustomerId = customerId; Amount = amount;
        Currency = currency.ToUpperInvariant(); Provider = provider; ProviderReference = $"demo-{Id:N}";
        Status = PaymentStatus.Charged; CreatedAtUtc = UpdatedAtUtc = DateTimeOffset.UtcNow;
        _statusHistory.Add(PaymentStatusHistory.Create(Id, Status, CreatedAtUtc));
    }
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid CustomerId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = null!;
    public string Provider { get; private set; } = null!;
    public string ProviderReference { get; private set; } = null!;
    public PaymentStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long ConcurrencyVersion { get; private set; } = 1;
    public IReadOnlyCollection<Refund> Refunds => _refunds;
    public IReadOnlyCollection<PaymentStatusHistory> StatusHistory => _statusHistory;
    public void RecordRefund(decimal amount)
    {
        if (amount <= 0 || amount > Amount - _refunds.Sum(x => x.Amount)) throw new InvalidOperationException("Refund amount exceeds the refundable balance.");
        _refunds.Add(global::ESoft.Payments.Service.Domain.Refund.Create(Id, amount, Currency));
        if (_refunds.Sum(x => x.Amount) == Amount) Status = PaymentStatus.Refunded;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        ConcurrencyVersion++;
        _statusHistory.Add(PaymentStatusHistory.Create(Id, Status, UpdatedAtUtc));
    }
}

public sealed class Refund
{
    private Refund() { }
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = null!;
    public string ProviderReference { get; private set; } = null!;
    public RefundStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    internal static Refund Create(Guid paymentId, decimal amount, string currency) =>
        new() { Id = Guid.NewGuid(), PaymentId = paymentId, Amount = amount, Currency = currency, ProviderReference = $"demo-refund-{Guid.NewGuid():N}", Status = RefundStatus.Completed, CreatedAtUtc = DateTimeOffset.UtcNow };
}

public enum RefundStatus { Completed }

public sealed class PaymentStatusHistory
{
    private PaymentStatusHistory() { }
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public PaymentStatus Status { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    internal static PaymentStatusHistory Create(Guid paymentId, PaymentStatus status, DateTimeOffset at) =>
        new() { Id = Guid.NewGuid(), PaymentId = paymentId, Status = status, OccurredAtUtc = at };
}
