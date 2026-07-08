namespace ESoft.Payments.Service.Domain;

public interface IPaymentRepository
{
    Task<Payment> ChargeAsync(Guid orderId, Guid customerId, decimal amount, CancellationToken cancellationToken);

    Task RefundAsync(Guid paymentId, Guid orderId, CancellationToken cancellationToken);
}
