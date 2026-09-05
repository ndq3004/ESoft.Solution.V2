using ESoft.Commerce.Primitives;
using ESoft.Orders.Application;
using ESoft.Orders.Domain;
using ESoft.Orders.Infrastructure.Checkout;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ESoft.Feature4.Tests;

public sealed class CheckoutHappyPathTests
{
    private static readonly Guid CustomerId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid ProductId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly Guid VariantId = Guid.Parse("30000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Preview_uses_the_customer_cart_and_returns_server_calculated_totals()
    {
        var service = new CheckoutService(new FixedCartProvider(), new FixedQuoteProvider(),
            new DeterministicCheckoutPricingCalculator(), new DeterministicCheckoutInventoryValidator(),
            new NoPromotions());

        var preview = await service.PreviewAsync(CustomerId, Details());

        var line = Assert.Single(preview.Lines);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(50m, line.UnitPrice);
        Assert.Equal(100m, preview.Subtotal);
        Assert.Equal(0m, preview.ShippingTotal);
        Assert.Equal(100m, preview.Total);
        Assert.Equal("USD", preview.Currency);
    }

    [Fact]
    public async Task Submit_persists_checkout_snapshot_and_replay_returns_the_same_order()
    {
        var orders = new MemoryOrderRepository();
        var submissions = new MemorySubmissionStore();
        var publisher = new CountingPublisher();
        var unitOfWork = new CountingUnitOfWork();
        var handler = new CreateOrderHandler(orders, submissions, unitOfWork, new FixedQuoteProvider(),
            new NoPromotions(), publisher, NullLogger<CreateOrderHandler>.Instance);
        var calculatedAt = DateTimeOffset.Parse("2026-08-20T12:00:00Z");
        var snapshot = new OrderCheckoutSnapshot("buyer@example.com", "Buyer", "1 Billing Road", "Standard",
            "card_ref_1", 0m, calculatedAt);
        var command = new CreateOrderCommand(CustomerId, "1 Shipping Road",
            [new RequestedOrderLine(ProductId, VariantId, 2)], "stable-key", CustomerId, "Customer", snapshot);

        var accepted = await handler.Handle(command, default);
        var replay = await handler.Handle(command, default);

        Assert.Equal(accepted.OrderId, replay.OrderId);
        var order = Assert.Single(orders.Orders);
        Assert.Equal("buyer@example.com", order.ContactEmail);
        Assert.Equal("1 Billing Road", order.BillingAddress);
        Assert.Equal("Standard", order.ShippingMethod);
        Assert.Equal("card_ref_1", order.PaymentMethod);
        Assert.Equal(calculatedAt, order.CalculatedAtUtc);
        Assert.Equal(100m, order.TotalAmount);
        Assert.Equal(1, publisher.Count);
        Assert.Equal(1, unitOfWork.Count);
    }

    private static CheckoutDetails Details() => new("buyer@example.com", "Buyer", "1 Shipping Road",
        "1 Billing Road", "Standard", "card_ref_1");

    private sealed class FixedCartProvider : ICheckoutCartProvider
    {
        public Task<CheckoutCartSnapshot> GetAsync(Guid customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CheckoutCartSnapshot(customerId, [new CheckoutLineInput(ProductId, VariantId, 2)],
                DateTimeOffset.UtcNow));
    }

    private sealed class FixedQuoteProvider : IProductQuoteProvider
    {
        public Task<TrustedProductQuote> GetAsync(Guid productId, Guid? variantId, DateTimeOffset calculationTimeUtc,
            CancellationToken cancellationToken = default) => Task.FromResult(new TrustedProductQuote(ProductId, VariantId,
            "SKU-1", "Trusted product", new Money(50m, "USD"),
            Guid.Parse("40000000-0000-0000-0000-000000000001"), calculationTimeUtc));
    }

    private sealed class NoPromotions : IPromotionPricingProvider
    {
        public Task<PromotionPricingResult> EvaluateAsync(
            PromotionPricingRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PromotionPricingResult(0m, false, [], []));

        public Task ReserveAsync(PromotionPricingRequest request, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task ConsumeAsync(
            Guid promotionId,
            Guid customerId,
            Guid orderId,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task ReleaseAsync(
            Guid promotionId,
            Guid customerId,
            Guid orderId,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class MemoryOrderRepository : IOrderRepository
    {
        public List<Order> Orders { get; } = [];
        public Task AddAsync(Order order, CancellationToken cancellationToken = default) { Orders.Add(order); return Task.CompletedTask; }
        public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Orders.SingleOrDefault(order => order.Id == id));
        public Task UpdateAsync(Order order, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class MemorySubmissionStore : IOrderSubmissionStore
    {
        private readonly List<OrderSubmission> submissions = [];
        public Task<OrderSubmission?> FindAsync(Guid customerId, string idempotencyKey, CancellationToken cancellationToken) =>
            Task.FromResult(submissions.SingleOrDefault(x => x.CustomerId == customerId && x.IdempotencyKey == idempotencyKey));
        public Task AddAsync(OrderSubmission submission, CancellationToken cancellationToken) { submissions.Add(submission); return Task.CompletedTask; }
    }

    private sealed class CountingPublisher : IOrderIntegrationEventPublisher
    {
        public int Count { get; private set; }
        public Task PublishSubmittedAsync(Order order, Guid? actorId, string actorType, CancellationToken cancellationToken)
        { Count++; return Task.CompletedTask; }
        public Task PublishCancelledAsync(Guid orderId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class CountingUnitOfWork : IOrderUnitOfWork
    {
        public int Count { get; private set; }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) { Count++; return Task.CompletedTask; }
    }
}
