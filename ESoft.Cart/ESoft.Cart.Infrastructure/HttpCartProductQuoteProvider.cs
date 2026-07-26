using System.Net;
using System.Net.Http.Json;
using ESoft.Cart.Application;
using ESoft.Commerce.Primitives;

namespace ESoft.Cart.Infrastructure;

public sealed class HttpCartProductQuoteProvider(HttpClient httpClient) : ICartProductQuoteProvider
{
    public async Task<CartProductQuote> GetAsync(
        Guid productId,
        Guid? variantId,
        DateTimeOffset calculationTimeUtc,
        CancellationToken cancellationToken)
    {
        var path = $"api/v1/products/{productId:D}/quote?atUtc={Uri.EscapeDataString(calculationTimeUtc.ToString("O"))}";
        if (variantId is { } id) path += $"&variantId={id:D}";
        using var response = await httpClient.GetAsync(path, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new KeyNotFoundException($"Product '{productId}' was not found.");
        response.EnsureSuccessStatusCode();
        var quote = await response.Content.ReadFromJsonAsync<CartProductQuote>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Products returned an empty quote.");
        var rounded = new Money(quote.UnitPrice, new Currency(quote.Currency));
        return quote with { UnitPrice = rounded.Amount, Currency = rounded.Currency.Code };
    }
}
