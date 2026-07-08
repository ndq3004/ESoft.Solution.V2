using MediatR;

namespace ESoft.Payments.Service.Application;

public sealed record ChargePaymentCommand(Guid OrderId, Guid CustomerId, decimal Amount) : IRequest<ChargePaymentResult>;

public sealed record ChargePaymentResult(Guid PaymentId);
