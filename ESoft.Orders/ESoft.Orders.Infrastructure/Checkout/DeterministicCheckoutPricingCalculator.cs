using ESoft.Orders.Application;

namespace ESoft.Orders.Infrastructure.Checkout;

/// <summary>Local deterministic pricing until Promotions/Tax/Shipping expose their versioned checkout contracts.</summary>
public sealed class DeterministicCheckoutPricingCalculator : ICheckoutPricingCalculator
{
    public CheckoutTotals Calculate(decimal subtotal, string currency, string shippingMethod)
    {
        if (!StringComparer.OrdinalIgnoreCase.Equals(currency, "USD"))
            throw new InvalidOperationException("The local checkout demonstrator supports USD only.");
        var shipping = shippingMethod.Equals("Express", StringComparison.OrdinalIgnoreCase)
            ? 18m
            : subtotal >= 75m ? 0m : 8m;
        return new CheckoutTotals(0m, 0m, shipping);
    }
}
