using ESoft.Payments.Service.Domain;
using Microsoft.EntityFrameworkCore;

namespace ESoft.Payments.Service.Infrastructure;

public sealed class EfPaymentRepository(PaymentsDbContext db) : IPaymentRepository
{
    public async Task<Payment> ChargeAsync(Guid orderId, Guid customerId, decimal amount, string currency, CancellationToken cancellationToken)
    {
        var existing = await db.Payments.SingleOrDefaultAsync(x => x.OrderId == orderId, cancellationToken);
        if (existing is not null) return existing;
        var payment = new Payment(orderId, customerId, amount, currency);
        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);
        return payment;
    }

    public async Task RefundAsync(Guid paymentId, Guid orderId, decimal? amount, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        var payment = await db.Payments.Include(x => x.Refunds).Include(x => x.StatusHistory)
            .SingleOrDefaultAsync(x => paymentId == Guid.Empty ? x.OrderId == orderId : x.Id == paymentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Payment for order '{orderId}' was not found.");
        payment.RecordRefund(amount ?? payment.Amount - payment.Refunds.Sum(x => x.Amount));
        db.Entry(payment.Refunds.Last()).State = EntityState.Added;
        db.Entry(payment.StatusHistory.Last()).State = EntityState.Added;
        await db.SaveChangesAsync(cancellationToken);
    }
}
