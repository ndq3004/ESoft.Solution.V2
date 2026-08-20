using ESoft.Commerce.Primitives;

namespace ESoft.Orders.Application;

public sealed record CheckoutDetails(
    string ContactEmail,
    string ContactName,
    string ShippingAddress,
    string BillingAddress,
    string ShippingMethod,
    string PaymentMethod);

public sealed record CheckoutCartSnapshot(Guid CustomerId, IReadOnlyCollection<CheckoutLineInput> Lines, DateTimeOffset ValidatedAtUtc);

public sealed record CheckoutLineInput(Guid ProductId, Guid? VariantId, int Quantity);

public interface ICheckoutCartProvider
{
    Task<CheckoutCartSnapshot> GetAsync(Guid customerId, CancellationToken cancellationToken = default);
}

public sealed record CheckoutPreview(
    IReadOnlyCollection<CheckoutPreviewLine> Lines,
    decimal Subtotal,
    decimal DiscountTotal,
    decimal TaxTotal,
    decimal ShippingTotal,
    decimal Total,
    string Currency,
    DateTimeOffset CalculatedAtUtc);

public sealed record CheckoutPreviewLine(
    Guid ProductId, Guid VariantId, string Sku, string DisplayName, int Quantity,
    decimal UnitPrice, decimal LineTotal, string Currency, Guid PriceVersion);

public interface ICheckoutPricingCalculator
{
    CheckoutTotals Calculate(decimal subtotal, string currency, string shippingMethod);
}

public sealed record CheckoutTotals(decimal Discount, decimal Tax, decimal Shipping);

public interface ICheckoutInventoryValidator
{
    Task ValidateAsync(IReadOnlyCollection<CheckoutLineInput> lines, CancellationToken cancellationToken = default);
}

public sealed class CheckoutService(
    ICheckoutCartProvider cartProvider,
    IProductQuoteProvider quoteProvider,
    ICheckoutPricingCalculator calculator,
    ICheckoutInventoryValidator inventoryValidator)
{
    public async Task<CheckoutPreview> PreviewAsync(
        Guid customerId,
        CheckoutDetails details,
        CancellationToken cancellationToken = default)
    {
        var cart = await cartProvider.GetAsync(customerId, cancellationToken);
        if (cart.CustomerId != customerId)
            throw new InvalidOperationException("The Cart snapshot does not belong to the authenticated customer.");
        var requestedLines = cart.Lines;
        Validate(details, requestedLines);
        await inventoryValidator.ValidateAsync(requestedLines, cancellationToken);
        var calculatedAtUtc = DateTimeOffset.UtcNow;
        var lines = new List<CheckoutPreviewLine>(requestedLines.Count);
        foreach (var requested in requestedLines)
        {
            var quote = await quoteProvider.GetAsync(requested.ProductId, requested.VariantId, calculatedAtUtc, cancellationToken);
            lines.Add(new CheckoutPreviewLine(quote.ProductId, quote.VariantId, quote.Sku, quote.DisplayName,
                requested.Quantity, quote.UnitPrice.Amount, quote.UnitPrice.Amount * requested.Quantity,
                quote.UnitPrice.Currency.Code, quote.PriceVersion));
        }
        var currency = lines.Select(line => line.Currency).Distinct(StringComparer.OrdinalIgnoreCase).Single();
        var subtotal = lines.Sum(line => line.LineTotal);
        var totals = calculator.Calculate(subtotal, currency, details.ShippingMethod);
        return new CheckoutPreview(lines, subtotal, totals.Discount, totals.Tax, totals.Shipping,
            subtotal - totals.Discount + totals.Tax + totals.Shipping, currency, calculatedAtUtc);
    }

    private static void Validate(CheckoutDetails details, IReadOnlyCollection<CheckoutLineInput> lines)
    {
        if (lines.Count == 0 || lines.Any(line => line.ProductId == Guid.Empty || line.Quantity is < 1 or > 1000))
            throw new ArgumentException("Checkout must contain valid product lines.", nameof(lines));
        if (string.IsNullOrWhiteSpace(details.ContactEmail) || string.IsNullOrWhiteSpace(details.ContactName) ||
            string.IsNullOrWhiteSpace(details.ShippingAddress) || string.IsNullOrWhiteSpace(details.BillingAddress) ||
            string.IsNullOrWhiteSpace(details.ShippingMethod) || string.IsNullOrWhiteSpace(details.PaymentMethod))
            throw new ArgumentException("Checkout contact, addresses, shipping method and payment method are required.", nameof(details));
    }
}
