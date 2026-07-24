using MediatR;

namespace ESoft.Payments.Service.Application;

public sealed record RefundPaymentCommand(Guid OrderId, Guid PaymentId, decimal? Amount) : IRequest;
