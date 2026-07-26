using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ESoft.Orders.Application;

public static class OrderSubmissionFingerprint
{
    public static string Create(
        Guid customerId,
        string shipToAddress,
        IEnumerable<RequestedOrderLine> lines)
    {
        var canonicalLines = lines.Select(line => string.Join('|',
            line.ProductId.ToString("N"),
            line.VariantId?.ToString("N") ?? string.Empty,
            line.Quantity.ToString(CultureInfo.InvariantCulture),
            string.Empty));
        var canonical = string.Join('\n',
            customerId.ToString("N"),
            shipToAddress.Trim(),
            string.Join('\n', canonicalLines));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
