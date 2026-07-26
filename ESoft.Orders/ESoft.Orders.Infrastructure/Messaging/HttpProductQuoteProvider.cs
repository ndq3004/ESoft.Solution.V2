using System.Net;
using System.Net.Http.Json;
using ESoft.Commerce.Primitives;
using ESoft.Orders.Application;

namespace ESoft.Orders.Infrastructure.Messaging;

public sealed class HttpProductQuoteProvider(HttpClient httpClient) : IProductQuoteProvider
{
    public async Task<TrustedProductQuote> GetAsync(
        Guid productId,
        Guid? variantId,
        DateTimeOffset calculationTimeUtc,
        CancellationToken cancellationToken)
    {
        var path = $"api/v1/products/{productId:D}/quote?atUtc={Uri.EscapeDataString(calculationTimeUtc.ToString("O"))}";
        if (variantId is { } id)
            path += $"&variantId={id:D}";
        using var response = await httpClient.GetAsync(path, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new KeyNotFoundException($"Product '{productId}' was not found.");
        if (response.StatusCode == HttpStatusCode.Conflict ||
            response.StatusCode == HttpStatusCode.BadRequest)
            throw new InvalidOperationException($"Product '{productId}' is not sellable.");
        response.EnsureSuccessStatusCode();
        var quote = await response.Content.ReadFromJsonAsync<ProductQuoteDto>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Products returned an empty quote.");
        if (quote.ProductId != productId ||
            variantId is { } requestedVariant && quote.VariantId != requestedVariant)
            throw new InvalidOperationException("Products returned a quote for a different sellable unit.");
        return new TrustedProductQuote(
            quote.ProductId,
            quote.VariantId,
            quote.Sku,
            quote.DisplayName,
            new Money(quote.UnitPrice, new Currency(quote.Currency)),
            quote.PriceVersion,
            quote.CalculatedAtUtc);
    }

    private sealed record ProductQuoteDto(
        Guid ProductId,
        Guid VariantId,
        string Sku,
        string DisplayName,
        decimal UnitPrice,
        string Currency,
        Guid PriceVersion,
        DateTimeOffset CalculatedAtUtc);
}
