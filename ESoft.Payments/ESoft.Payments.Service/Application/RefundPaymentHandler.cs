using ESoft.Payments.Service.Domain;
using MediatR;

namespace ESoft.Payments.Service.Application;

public sealed class RefundPaymentHandler(
    IPaymentRepository paymentRepository,
    ILogger<RefundPaymentHandler> logger) : IRequestHandler<RefundPaymentCommand>
{
    public async Task Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        await paymentRepository.RefundAsync(request.PaymentId, request.OrderId, request.Amount, cancellationToken);
        logger.LogWarning("Refunded payment {PaymentId} for order {OrderId}.", request.PaymentId, request.OrderId);
    }
}
