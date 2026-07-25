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
        IEnumerable<OrderLine> lines)
    {
        var canonicalLines = lines.Select(line => string.Join('|',
            line.ProductId.ToString("N"),
            line.VariantId?.ToString("N") ?? string.Empty,
            line.Sku,
            line.DisplayName,
            line.Quantity.ToString(CultureInfo.InvariantCulture),
            line.UnitPrice.ToString(CultureInfo.InvariantCulture),
            line.Discount.ToString(CultureInfo.InvariantCulture),
            line.Tax.ToString(CultureInfo.InvariantCulture),
            line.Currency.ToUpperInvariant()));
        var canonical = string.Join('\n',
            customerId.ToString("N"),
            shipToAddress.Trim(),
            string.Join('\n', canonicalLines));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
