using ESoft.Commerce.Primitives;

namespace ESoft.Orders.Application;

public interface IProductQuoteProvider
{
    Task<TrustedProductQuote> GetAsync(
        Guid productId,
        Guid? variantId,
        DateTimeOffset calculationTimeUtc,
        CancellationToken cancellationToken);
}

public sealed record TrustedProductQuote(
    Guid ProductId,
    Guid VariantId,
    string Sku,
    string DisplayName,
    Money UnitPrice,
    Guid PriceVersion,
    DateTimeOffset CalculatedAtUtc);
