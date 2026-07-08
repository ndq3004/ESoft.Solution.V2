namespace ESoft.Payments.Service.Domain;

public sealed class Payment
{
    public Payment(Guid orderId, Guid customerId, decimal amount)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        CustomerId = customerId;
        Amount = amount;
        Status = PaymentStatus.Charged;
    }

    public Guid Id { get; }

    public Guid OrderId { get; }

    public Guid CustomerId { get; }

    public decimal Amount { get; }

    public PaymentStatus Status { get; private set; }

    public void Refund() => Status = PaymentStatus.Refunded;
}
