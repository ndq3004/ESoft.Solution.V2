using System.Security.Cryptography;
using System.Text;

namespace ESoft.Products.Application.Products;

public static class ProductCreateIdempotency
{
    public const string CommandType = "CreateProductV1";
    public const int MaximumKeyLength = 128;

    public static string NormalizeKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new CatalogIdempotencyKeyException(
                "IDEMPOTENCY_KEY_REQUIRED",
                "Idempotency-Key is required when creating a Product.");

        var normalized = value.Trim();
        if (normalized.Length > MaximumKeyLength ||
            normalized.Any(character => character is < '!' or > '~'))
            throw new CatalogIdempotencyKeyException(
                "IDEMPOTENCY_KEY_INVALID",
                $"Idempotency-Key must contain 1-{MaximumKeyLength} visible ASCII characters without whitespace.");

        return normalized.ToUpperInvariant();
    }

    public static string Fingerprint(CreateProductCommand command)
    {
        var name = (command.Name ?? string.Empty).Trim();
        var description = (command.Description ?? string.Empty).Trim();
        var brand = command.BrandId?.ToString("N") ?? "-";
        var canonical = $"{name.Length}:{name}|{description.Length}:{description}|{brand}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}

public sealed class CatalogIdempotencyKeyException(string code, string message)
    : InvalidOperationException(message)
{
    public string Code { get; } = code;
}
