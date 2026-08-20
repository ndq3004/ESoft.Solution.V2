using ESoft.Cart.Application;
using ESoft.Cart.Domain;
using ESoft.Cart.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ESoft.Feature3.Tests;

public sealed class CartHappyPathTests
{
    [Fact]
    public async Task Saves_revalidates_and_returns_a_trusted_checkout_snapshot()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<CartDbContext>().UseSqlite(connection).Options;
        await using (var setup = new CartDbContext(options)) await setup.Database.EnsureCreatedAsync();

        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var variantId = Guid.NewGuid();
        await using (var writeContext = new CartDbContext(options))
        {
            var service = new CartService(new EfCartRepository(writeContext), new FixedQuoteProvider(productId, variantId));
            await service.SetItemAsync(customerId, new CartItemInput(productId, variantId, 2));
        }

        await using var readContext = new CartDbContext(options);
        var verified = new CartService(new EfCartRepository(readContext), new FixedQuoteProvider(productId, variantId));
        var snapshot = await verified.CreateCheckoutSnapshotAsync(customerId);

        var line = Assert.Single(snapshot.Items);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(89m, line.UnitPrice);
        Assert.Equal(178m, snapshot.Subtotal);
        Assert.Equal("USD", snapshot.Currency);
    }

    private sealed class FixedQuoteProvider(Guid productId, Guid variantId) : ICartProductQuoteProvider
    {
        public Task<CartProductQuote> GetAsync(Guid requestedProductId, Guid? requestedVariantId, DateTimeOffset calculationTimeUtc, CancellationToken cancellationToken) =>
            Task.FromResult(new CartProductQuote(productId, variantId, "RUNNER-01", "Air Knit Runner", 89m, "USD", Guid.Parse("11111111-1111-1111-1111-111111111111"), calculationTimeUtc));
    }
}
