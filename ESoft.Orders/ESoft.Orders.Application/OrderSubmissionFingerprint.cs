using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ESoft.Orders.Domain;

namespace ESoft.Orders.Application;

public static class OrderSubmissionFingerprint
{
    public static string Create(
        Guid customerId,
        string shipToAddress,
        IEnumerable<RequestedOrderLine> lines,
        OrderCheckoutSnapshot? checkout = null,
        IEnumerable<string>? promotionCodes = null)
    {
        var canonicalLines = lines.Select(line => string.Join('|',
            line.ProductId.ToString("N"),
            line.VariantId?.ToString("N") ?? string.Empty,
            line.Quantity.ToString(CultureInfo.InvariantCulture),
            string.Empty));
        var canonical = string.Join('\n',
            customerId.ToString("N"),
            shipToAddress.Trim(),
            checkout?.ContactEmail.Trim().ToUpperInvariant() ?? string.Empty,
            checkout?.ContactName.Trim() ?? string.Empty,
            checkout?.BillingAddress.Trim() ?? string.Empty,
            checkout?.ShippingMethod.Trim().ToUpperInvariant() ?? string.Empty,
            checkout?.PaymentMethod.Trim().ToUpperInvariant() ?? string.Empty,
            string.Join('|', (promotionCodes ?? []).Select(x => x.Trim().ToUpperInvariant()).OrderBy(x => x, StringComparer.Ordinal)),
            string.Join('\n', canonicalLines));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
