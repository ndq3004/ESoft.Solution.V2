using System.Net.Http.Headers;
using System.Net.Http.Json;
using ESoft.CRM.Application.Wishlists;

namespace ESoft.CRM.API.Wishlists;

public sealed class HttpWishlistCartClient(HttpClient client, IHttpContextAccessor context) : IWishlistCartClient
{
    public async Task<WishlistCartResult> SetItemAsync(Guid customerId, Guid productId, Guid variantId, int quantity, string idempotencyKey, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "api/v1/carts/me/items")
        { Content = JsonContent.Create(new SetCartItemRequest(productId, variantId, quantity)) };
        if (!AuthenticationHeaderValue.TryParse(context.HttpContext?.Request.Headers.Authorization.ToString(), out var auth))
            throw new WishlistCartUnavailableException("An authenticated Cart request is required.");
        request.Headers.Authorization = auth;
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        if (context.HttpContext?.Request.Headers.TryGetValue("X-Correlation-ID", out var correlation) == true)
            request.Headers.TryAddWithoutValidation("X-Correlation-ID", correlation.ToArray());
        try
        {
            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) throw new WishlistCartUnavailableException($"Cart item update failed with status {(int)response.StatusCode}.");
            var cart = await response.Content.ReadFromJsonAsync<CartResponse>(ct) ?? throw new WishlistCartUnavailableException("Cart returned an empty response.");
            if (cart.CustomerId != customerId) throw new WishlistCartUnavailableException("Cart returned data for a different customer.");
            var line = cart.Items.SingleOrDefault(x => x.VariantId == variantId && x.ProductId == productId)
                ?? throw new WishlistCartUnavailableException("Cart did not return the moved variant.");
            if (line.PriceVersion is null || line.QuotedAtUtc is null || string.IsNullOrWhiteSpace(line.Sku) || string.IsNullOrWhiteSpace(line.Currency))
                throw new WishlistCartUnavailableException("Cart returned an incomplete current quote.");
            return new(cart.CustomerId, line.ProductId, variantId, line.Quantity, line.ProductName, line.Sku,
                line.UnitPrice, line.Currency, line.PriceVersion.Value, line.QuotedAtUtc.Value, cart.Subtotal);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new WishlistCartUnavailableException("Cart item update timed out."); }
        catch (HttpRequestException ex) { throw new WishlistCartUnavailableException("Cart item update failed.", ex); }
    }
    private sealed record SetCartItemRequest(Guid ProductId, Guid VariantId, int Quantity);
    private sealed record CartResponse(Guid CustomerId, IReadOnlyCollection<CartItemResponse> Items, decimal Subtotal, string? Currency);
    private sealed record CartItemResponse(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal,
        Guid? VariantId, string? Sku, string? Currency, Guid? PriceVersion, DateTimeOffset? QuotedAtUtc);
}
