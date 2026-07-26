namespace ESoft.Cart.Application;

public interface ICartProductQuoteProvider
{
    Task<CartProductQuote> GetAsync(
        Guid productId,
        Guid? variantId,
        DateTimeOffset calculationTimeUtc,
        CancellationToken cancellationToken);
}

public sealed record CartProductQuote(
    Guid ProductId,
    Guid VariantId,
    string Sku,
    string DisplayName,
    decimal UnitPrice,
    string Currency,
    Guid PriceVersion,
    DateTimeOffset CalculatedAtUtc);
