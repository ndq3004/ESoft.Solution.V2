using ESoft.Orders.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ESoft.Orders.Application;

public sealed class CreateOrderHandler(
    IOrderRepository orderRepository,
    IOrderSubmissionStore submissionStore,
    IOrderUnitOfWork unitOfWork,
    IOrderIntegrationEventPublisher integrationEventPublisher,
    ILogger<CreateOrderHandler> logger) : IRequestHandler<CreateOrderCommand, CreateOrderResult>
{
    public async Task<CreateOrderResult> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var fingerprint = OrderSubmissionFingerprint.Create(
            request.CustomerId,
            request.ShipToAddress,
            request.Lines);
        var existing = await submissionStore.FindAsync(
            request.CustomerId,
            request.IdempotencyKey,
            cancellationToken);
        if (existing is not null)
        {
            if (!StringComparer.Ordinal.Equals(existing.RequestFingerprint, fingerprint))
                throw new IdempotencyConflictException(request.IdempotencyKey);

            return new CreateOrderResult(existing.OrderId, existing.TotalAmount);
        }

        var order = Order.Submit(request.CustomerId, request.ShipToAddress, request.Lines);
        await orderRepository.AddAsync(order, cancellationToken);
        await submissionStore.AddAsync(
            new OrderSubmission(
                request.CustomerId,
                request.IdempotencyKey,
                fingerprint,
                order.Id,
                order.TotalAmount,
                DateTimeOffset.UtcNow),
            cancellationToken);

        await integrationEventPublisher.PublishSubmittedAsync(
            order, request.ActorId, request.ActorType, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Order {OrderId} submitted and saga started.", order.Id);
        return new CreateOrderResult(order.Id, order.TotalAmount);
    }
}

public sealed class IdempotencyConflictException(string idempotencyKey)
    : InvalidOperationException($"Idempotency key '{idempotencyKey}' was already used for a different request.");
