using System.Collections.Concurrent;
using ESoft.Payments.Service.Domain;

namespace ESoft.Payments.Service.Infrastructure;

public sealed class InMemoryPaymentRepository : IPaymentRepository
{
    private readonly ConcurrentDictionary<Guid, Payment> _paymentsById = new();

    public Task<Payment> ChargeAsync(Guid orderId, Guid customerId, decimal amount, CancellationToken cancellationToken)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Payment amount must be greater than zero.");
        }

        var payment = new Payment(orderId, customerId, amount);
        _paymentsById[payment.Id] = payment;
        return Task.FromResult(payment);
    }

    public Task RefundAsync(Guid paymentId, Guid orderId, CancellationToken cancellationToken)
    {
        var payment = paymentId == Guid.Empty
            ? _paymentsById.Values.FirstOrDefault(item => item.OrderId == orderId)
            : _paymentsById.GetValueOrDefault(paymentId);

        payment?.Refund();
        return Task.CompletedTask;
    }
}
