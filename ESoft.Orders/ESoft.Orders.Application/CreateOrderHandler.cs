using ESoft.Orders.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ESoft.Orders.Application;

public sealed class CreateOrderHandler(
    IOrderRepository orderRepository,
    IOrderSubmissionStore submissionStore,
    IOrderUnitOfWork unitOfWork,
    IProductQuoteProvider productQuoteProvider,
    IPromotionPricingProvider promotionPricingProvider,
    IOrderIntegrationEventPublisher integrationEventPublisher,
    ILogger<CreateOrderHandler> logger) : IRequestHandler<CreateOrderCommand, CreateOrderResult>
{
    public async Task<CreateOrderResult> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var fingerprint = OrderSubmissionFingerprint.Create(
            request.CustomerId,
            request.ShipToAddress,
            request.Lines,
            request.Checkout,
            request.PromotionCodes);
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

        var calculationTimeUtc = DateTimeOffset.UtcNow;
        var lines = new List<OrderLine>(request.Lines.Count);
        foreach (var requestedLine in request.Lines)
        {
            if (requestedLine.Quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(request.Lines), "Quantity must be positive.");
            var quote = await productQuoteProvider.GetAsync(
                requestedLine.ProductId,
                requestedLine.VariantId,
                calculationTimeUtc,
                cancellationToken);
            lines.Add(new OrderLine(
                quote.ProductId,
                requestedLine.Quantity,
                quote.UnitPrice.Amount,
                quote.VariantId,
                quote.Sku,
                quote.DisplayName,
                quote.UnitPrice.Currency.Code,
                priceVersion: quote.PriceVersion,
                priceCalculatedAtUtc: quote.CalculatedAtUtc));
        }
        var currency = lines.Select(x => x.Currency).Distinct(StringComparer.OrdinalIgnoreCase).Single();
        var orderId = Guid.NewGuid();
        var promotionRequest = new PromotionPricingRequest(request.CustomerId, orderId,
            lines.Select(x => new PromotionPricingLine(x.ProductId, x.Quantity * x.UnitPrice, [])).ToArray(),
            lines.Sum(x => x.Quantity * x.UnitPrice), currency, calculationTimeUtc, request.PromotionCodes ?? []);
        var promotion = await promotionPricingProvider.EvaluateAsync(promotionRequest, cancellationToken);
        if (promotion.Rejections.Count > 0)
            throw new InvalidOperationException($"Promotion rejected: {string.Join(", ", promotion.Rejections.Select(x => $"{x.Code} ({x.Reason})"))}.");
        if (promotion.Applied.Count > 0) await promotionPricingProvider.ReserveAsync(promotionRequest, cancellationToken);
        try
        {
            var discountedLines = ApplyDiscount(lines, promotion.DiscountTotal);
            var checkout = request.Checkout is null ? null : request.Checkout with { ShippingTotal = promotion.FreeShipping ? 0m : request.Checkout.ShippingTotal };
            var snapshots = promotion.Applied.Select(x => new AppliedPromotionSnapshot(x.PromotionId, x.Code, x.PromotionVersion, x.Discount, currency, calculationTimeUtc)).ToArray();
            var order = Order.Submit(request.CustomerId, request.ShipToAddress, discountedLines, checkout, snapshots, orderId);
            await orderRepository.AddAsync(order, cancellationToken);
            await submissionStore.AddAsync(new OrderSubmission(request.CustomerId, request.IdempotencyKey, fingerprint, order.Id, order.TotalAmount, DateTimeOffset.UtcNow), cancellationToken);
            await integrationEventPublisher.PublishSubmittedAsync(order, request.ActorId, request.ActorType, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            foreach (var item in promotion.Applied) await promotionPricingProvider.ConsumeAsync(item.PromotionId, request.CustomerId, order.Id, cancellationToken);
            logger.LogInformation("Order {OrderId} submitted and saga started.", order.Id);
            return new CreateOrderResult(order.Id, order.TotalAmount);
        }
        catch
        {
            foreach (var item in promotion.Applied) await promotionPricingProvider.ReleaseAsync(item.PromotionId, request.CustomerId, orderId, cancellationToken);
            throw;
        }

    }
    private static IReadOnlyCollection<OrderLine> ApplyDiscount(IReadOnlyCollection<OrderLine> lines, decimal discount)
    {
        var remaining = discount;
        return lines.Select(line => { var applied = Math.Min(remaining, line.Quantity * line.UnitPrice); remaining -= applied; return new OrderLine(line.ProductId, line.Quantity, line.UnitPrice, line.VariantId, line.Sku, line.DisplayName, line.Currency, applied, line.Tax, line.PriceVersion, line.PriceCalculatedAtUtc); }).ToArray();
    }
}

public sealed class IdempotencyConflictException(string idempotencyKey)
    : InvalidOperationException($"Idempotency key '{idempotencyKey}' was already used for a different request.");
