namespace ESoft.Orders.Infrastructure.Persistence;

public sealed class OrderSubmissionRecord
{
    public Guid CustomerId { get; init; }
    public string IdempotencyKey { get; init; } = null!;
    public string RequestFingerprint { get; init; } = null!;
    public Guid OrderId { get; init; }
    public decimal TotalAmount { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
}
