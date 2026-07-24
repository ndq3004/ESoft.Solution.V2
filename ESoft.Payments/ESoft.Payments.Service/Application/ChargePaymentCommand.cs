using MediatR;

namespace ESoft.Payments.Service.Application;

public sealed record ChargePaymentCommand(Guid OrderId, Guid CustomerId, decimal Amount, string Currency) : IRequest<ChargePaymentResult>;

public sealed record ChargePaymentResult(Guid PaymentId);
