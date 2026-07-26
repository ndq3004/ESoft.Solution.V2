using ESoft.Commerce.Primitives;

namespace ESoft.Products.Domain;

public sealed class Product
{
    private readonly IReadOnlyCollection<ProductVariant> _variants;

    public Product(Guid id, string name, string description, string category, string brand,
        decimal rating, bool isActive, IEnumerable<ProductVariant> variants)
    {
        if (id == Guid.Empty) throw new ArgumentException("Product ID is required.", nameof(id));
        Id = id;
        Name = Require(name, nameof(name));
        Description = Require(description, nameof(description));
        Category = Require(category, nameof(category));
        Brand = Require(brand, nameof(brand));
        Rating = rating;
        IsActive = isActive;
        _variants = variants.ToArray();
        if (_variants.Count == 0) throw new ArgumentException("Product requires at least one variant.", nameof(variants));
        if (_variants.Select(x => x.Id).Distinct().Count() != _variants.Count ||
            _variants.Select(x => x.Sku.Value).Distinct(StringComparer.Ordinal).Count() != _variants.Count)
            throw new ArgumentException("Variant IDs and SKUs must be unique.", nameof(variants));
    }

    public Guid Id { get; }
    public string Name { get; }
    public string Description { get; }
    public string Category { get; }
    public string Brand { get; }
    public decimal Rating { get; }
    public bool IsActive { get; }
    public IReadOnlyCollection<ProductVariant> Variants => _variants;
    public ProductVariant DefaultVariant => _variants.First();
    public string Sku => DefaultVariant.Sku.Value;
    public decimal Price => DefaultVariant.CurrentPrice(DateTimeOffset.UtcNow).UnitPrice.Amount;
    public string Currency => DefaultVariant.CurrentPrice(DateTimeOffset.UtcNow).UnitPrice.Currency.Code;
    public bool InStock => IsActive && _variants.Any(x => x.IsActive && x.InStock);

    public ProductQuote Quote(Guid? variantId, DateTimeOffset atUtc)
    {
        if (!IsActive) throw new InvalidOperationException($"Product '{Id}' is not active.");
        var variant = variantId is { } id
            ? _variants.SingleOrDefault(x => x.Id == id)
            : _variants.Count == 1 ? _variants.Single() : throw new InvalidOperationException("Variant ID is required.");
        if (variant is null || !variant.IsActive || !variant.InStock)
            throw new InvalidOperationException("The selected product variant is not sellable.");
        var price = variant.CurrentPrice(atUtc);
        return new ProductQuote(Id, variant.Id, variant.Sku.Value, Name, price.UnitPrice, price.Id, atUtc);
    }

    private static string Require(string value, string parameter) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException($"{parameter} is required.", parameter)
            : value.Trim();
}

public readonly record struct Sku
{
    public Sku(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length > 100 ||
            normalized.Any(character => !char.IsLetterOrDigit(character) && character is not '-' and not '_' and not '.'))
            throw new ArgumentException("SKU is invalid.", nameof(value));
        Value = normalized;
    }

    public string Value { get; }
    public override string ToString() => Value;
}

public sealed class ProductVariant
{
    private readonly CatalogPrice[] _prices;

    public ProductVariant(Guid id, Sku sku, bool isActive, bool inStock, IEnumerable<CatalogPrice> prices)
    {
        if (id == Guid.Empty) throw new ArgumentException("Variant ID is required.", nameof(id));
        Id = id;
        Sku = sku;
        IsActive = isActive;
        InStock = inStock;
        _prices = prices.OrderBy(x => x.EffectiveFromUtc).ToArray();
        if (_prices.Length == 0) throw new ArgumentException("Variant requires at least one price.", nameof(prices));
        for (var index = 1; index < _prices.Length; index++)
            if (_prices[index - 1].EffectiveToUtc is null ||
                _prices[index - 1].EffectiveToUtc > _prices[index].EffectiveFromUtc)
                throw new ArgumentException("Price effective periods cannot overlap.", nameof(prices));
    }

    public Guid Id { get; }
    public Sku Sku { get; }
    public bool IsActive { get; }
    public bool InStock { get; }
    public IReadOnlyCollection<CatalogPrice> Prices => _prices;

    public CatalogPrice CurrentPrice(DateTimeOffset atUtc) =>
        _prices.SingleOrDefault(x =>
            x.EffectiveFromUtc <= atUtc &&
            (x.EffectiveToUtc is null || atUtc < x.EffectiveToUtc))
        ?? throw new InvalidOperationException($"No effective price exists for SKU '{Sku}'.");
}

public sealed record CatalogPrice(Guid Id, Money UnitPrice, DateTimeOffset EffectiveFromUtc, DateTimeOffset? EffectiveToUtc = null);
public sealed record ProductQuote(Guid ProductId, Guid VariantId, string Sku, string DisplayName, Money UnitPrice, Guid PriceVersion, DateTimeOffset CalculatedAtUtc);

public interface IProductRepository
{
    Task<IReadOnlyCollection<Product>> ListAsync(CancellationToken cancellationToken = default);
    Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken = default);
}
