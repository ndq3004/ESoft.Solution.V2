namespace ESoft.Orders.Application;

public interface IOrderSubmissionStore
{
    Task<OrderSubmission?> FindAsync(
        Guid customerId,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task AddAsync(OrderSubmission submission, CancellationToken cancellationToken);
}

public sealed record OrderSubmission(
    Guid CustomerId,
    string IdempotencyKey,
    string RequestFingerprint,
    Guid OrderId,
    decimal TotalAmount,
    DateTimeOffset CreatedAtUtc);
