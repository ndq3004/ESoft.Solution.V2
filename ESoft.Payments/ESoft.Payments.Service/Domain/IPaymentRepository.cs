namespace ESoft.Payments.Service.Domain;

public interface IPaymentRepository
{
    Task<Payment> ChargeAsync(Guid orderId, Guid customerId, decimal amount, string currency, CancellationToken cancellationToken);

    Task RefundAsync(Guid paymentId, Guid orderId, decimal? amount, CancellationToken cancellationToken);
}
