using ESoft.Payments.Service.Domain;
using MediatR;

namespace ESoft.Payments.Service.Application;

public sealed class ChargePaymentHandler(
    IPaymentRepository paymentRepository,
    ILogger<ChargePaymentHandler> logger) : IRequestHandler<ChargePaymentCommand, ChargePaymentResult>
{
    public async Task<ChargePaymentResult> Handle(ChargePaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.ChargeAsync(request.OrderId, request.CustomerId, request.Amount, request.Currency, cancellationToken);
        logger.LogInformation("Charged payment {PaymentId} for order {OrderId}.", payment.Id, request.OrderId);
        return new ChargePaymentResult(payment.Id);
    }
}
