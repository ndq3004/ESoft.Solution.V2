using System.Net;
using System.Text;
using ESoft.CRM.Application.Wishlists;
using ESoft.CRM.Infrastructure.ExternalClients;
using Xunit;

namespace ESoft.Feature7.Tests;

public sealed class WishlistCatalogClientTests
{
    [Fact]
    public async Task Client_retries_transient_response_and_maps_batch_by_variant()
    {
        var variantId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var handler = new SequenceHandler(
            new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            Json($$"""{"items":[{"productId":"{{productId}}","variantId":"{{variantId}}","productName":"Product","sku":"SKU","unitPrice":12.5,"currency":"USD","priceVersion":null,"availability":"InStock","availabilityAsOfUtc":null,"isSellable":true,"calculatedAtUtc":"2026-08-23T00:00:00Z"}]}"""));
        var client = new HttpWishlistCatalogClient(new HttpClient(handler) { BaseAddress = new Uri("http://products/") });

        var result = await client.GetVariantSnapshotsAsync([variantId], default);

        Assert.Equal(2, handler.CallCount);
        Assert.Equal(12.5m, result[variantId].UnitPrice);
        Assert.Equal(productId, result[variantId].ProductId);
    }

    [Fact]
    public async Task Client_throws_typed_error_after_non_transient_failure()
    {
        var handler = new SequenceHandler(new HttpResponseMessage(HttpStatusCode.BadRequest));
        var client = new HttpWishlistCatalogClient(new HttpClient(handler) { BaseAddress = new Uri("http://products/") });

        await Assert.ThrowsAsync<WishlistCatalogUnavailableException>(() =>
            client.GetVariantSnapshotsAsync([Guid.NewGuid()], default));
        Assert.Equal(1, handler.CallCount);
    }

    private static HttpResponseMessage Json(string content) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(content, Encoding.UTF8, "application/json")
    };

    private sealed class SequenceHandler(params HttpResponseMessage[] responses) : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> responses = new(responses);
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(responses.Dequeue());
        }
    }
}
