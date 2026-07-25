using ESoft.Orders.Application;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Orders.Infrastructure.Persistence;

public sealed class EfOrderSubmissionStore(OrdersDbContext db) : IOrderSubmissionStore
{
    public async Task<OrderSubmission?> FindAsync(
        Guid customerId,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var record = await db.OrderSubmissions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.CustomerId == customerId && x.IdempotencyKey == idempotencyKey,
                cancellationToken);
        return record is null
            ? null
            : new OrderSubmission(
                record.CustomerId,
                record.IdempotencyKey,
                record.RequestFingerprint,
                record.OrderId,
                record.TotalAmount,
                record.CreatedAtUtc);
    }

    public Task AddAsync(OrderSubmission submission, CancellationToken cancellationToken)
    {
        db.OrderSubmissions.Add(new OrderSubmissionRecord
        {
            CustomerId = submission.CustomerId,
            IdempotencyKey = submission.IdempotencyKey,
            RequestFingerprint = submission.RequestFingerprint,
            OrderId = submission.OrderId,
            TotalAmount = submission.TotalAmount,
            CreatedAtUtc = submission.CreatedAtUtc
        });
        return Task.CompletedTask;
    }
}
