using ESoft.Commerce.Primitives;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;

namespace ESoft.Products.Domain;

public readonly record struct Sku
{
    public Sku(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length > 100 ||
            normalized.Any(character =>
                !char.IsLetterOrDigit(character) && character is not '-' and not '_' and not '.'))
            throw new ArgumentException("SKU is invalid.", nameof(value));

        Value = normalized;
    }

    public string Value { get; }

    public override string ToString() => Value;
}

public sealed record ProductOptionDefinition
{
    private ProductOptionDefinition()
    {
        Key = null!;
        DisplayName = null!;
    }

    public ProductOptionDefinition(Guid id, string key, string displayName, int displayOrder)
    {
        if (id == Guid.Empty) throw new ArgumentException("Option definition ID is required.", nameof(id));
        Id = id;
        Key = Require(key, nameof(key)).ToUpperInvariant();
        DisplayName = Require(displayName, nameof(displayName));
        DisplayOrder = displayOrder;
    }

    public Guid Id { get; }
    public string Key { get; }
    public string DisplayName { get; }
    public int DisplayOrder { get; }

    private static string Require(string value, string parameter) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException($"{parameter} is required.", parameter)
            : value.Trim();
}

public sealed record VariantOptionValue
{
    private VariantOptionValue() => Value = null!;

    public VariantOptionValue(Guid optionDefinitionId, string value)
    {
        if (optionDefinitionId == Guid.Empty)
            throw new ArgumentException("Option definition ID is required.", nameof(optionDefinitionId));
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        OptionDefinitionId = optionDefinitionId;
        Value = value.Trim();
    }

    public Guid OptionDefinitionId { get; }
    public string Value { get; }
}

public sealed record CatalogPrice
{
    private CatalogPrice() => CurrencyCode = null!;

    public CatalogPrice(
        Guid id,
        Money unitPrice,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Price ID is required.", nameof(id));
        if (effectiveFromUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("Price effective-from time must be UTC.", nameof(effectiveFromUtc));
        if (effectiveToUtc is { } end && end.Offset != TimeSpan.Zero)
            throw new ArgumentException("Price effective-to time must be UTC.", nameof(effectiveToUtc));
        if (effectiveToUtc <= effectiveFromUtc)
            throw new ArgumentException("Price effective-to time must follow effective-from time.", nameof(effectiveToUtc));

        Id = id;
        Amount = unitPrice.Amount;
        CurrencyCode = unitPrice.Currency.Code;
        EffectiveFromUtc = effectiveFromUtc;
        EffectiveToUtc = effectiveToUtc;
    }

    public Guid Id { get; }
    public Money UnitPrice => new(Amount, new Currency(CurrencyCode));
    public DateTimeOffset EffectiveFromUtc { get; }
    public DateTimeOffset? EffectiveToUtc { get; }
    private decimal Amount { get; set; }
    private string CurrencyCode { get; set; }

    internal CatalogPrice CloseAt(DateTimeOffset effectiveToUtc) =>
        new(Id, UnitPrice, EffectiveFromUtc, effectiveToUtc);
}

public sealed class ProductVariant
{
    private readonly List<CatalogPrice> _prices = [];
    private readonly List<VariantOptionValue> _optionValues = [];
    private readonly List<CatalogImage> _images = [];
    private readonly ReadOnlyCollection<CatalogPrice> _pricesView;
    private readonly ReadOnlyCollection<VariantOptionValue> _optionValuesView;
    private readonly ReadOnlyCollection<CatalogImage> _imagesView;

    private ProductVariant()
    {
        OptionCombinationFingerprint = null!;
        _pricesView = _prices.AsReadOnly();
        _optionValuesView = _optionValues.AsReadOnly();
        _imagesView = _images.AsReadOnly();
    }

    public ProductVariant(
        Guid id,
        Sku sku,
        bool isActive,
        bool inStock,
        IEnumerable<CatalogPrice> prices,
        IEnumerable<VariantOptionValue>? optionValues = null,
        IEnumerable<CatalogImage>? images = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Variant ID is required.", nameof(id));
        EnsureValidSku(sku);
        Id = id;
        Sku = sku;
        IsActive = isActive;
        InStock = inStock;

        _optionValues = (optionValues ?? []).OrderBy(value => value.OptionDefinitionId).ToList();
        _optionValuesView = _optionValues.AsReadOnly();
        if (_optionValues.Select(value => value.OptionDefinitionId).Distinct().Count() != _optionValues.Count)
            throw new CatalogValidationException(
                [new("VARIANT_OPTION_VALUES_INVALID", "A Variant cannot contain multiple values for one option.")]);

        var canonicalOptionCombination = string.Join(
            "|",
            _optionValues.Select(value =>
            {
                var normalized = value.Value.Trim().ToUpperInvariant();
                return $"{value.OptionDefinitionId:N}:{normalized.Length}:{normalized}";
            }));
        OptionCombinationFingerprint = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(canonicalOptionCombination)));

        _prices = prices.OrderBy(price => price.EffectiveFromUtc).ThenBy(price => price.Id).ToList();
        _pricesView = _prices.AsReadOnly();
        EnsurePricePeriodsDoNotOverlap(_prices);

        _images = CatalogImage.Order(images ?? []).ToList();
        _imagesView = _images.AsReadOnly();
    }

    public Guid Id { get; }
    public Sku Sku { get; }
    public bool IsActive { get; private set; }
    public bool InStock { get; }
    public string OptionCombinationFingerprint { get; }
    public IReadOnlyCollection<VariantOptionValue> OptionValues => _optionValuesView;
    public IReadOnlyCollection<CatalogPrice> Prices => _pricesView;
    public IReadOnlyCollection<CatalogImage> Images => _imagesView;

    public CatalogPrice EffectivePrice(DateTimeOffset atUtc) =>
        _prices.SingleOrDefault(price =>
            price.EffectiveFromUtc <= atUtc &&
            (price.EffectiveToUtc is null || atUtc < price.EffectiveToUtc))
        ?? throw new InvalidOperationException($"No effective price exists for SKU '{Sku}'.");

    public CatalogPrice CurrentPrice(DateTimeOffset atUtc) => EffectivePrice(atUtc);

    public void SchedulePrice(CatalogPrice price)
    {
        ArgumentNullException.ThrowIfNull(price);
        if (_prices.Any(existing => existing.Id == price.Id))
            throw new CatalogConflictException(
                "VARIANT_PRICE_VERSION_DUPLICATE",
                "Price version IDs must be unique within a Variant.");

        var existingPrices = _prices.ToArray();
        var openCurrent = existingPrices.SingleOrDefault(existing =>
            existing.EffectiveFromUtc < price.EffectiveFromUtc && existing.EffectiveToUtc is null);
        if (openCurrent is not null)
            existingPrices[Array.IndexOf(existingPrices, openCurrent)] = openCurrent.CloseAt(price.EffectiveFromUtc);

        var prices = existingPrices.Append(price)
            .OrderBy(item => item.EffectiveFromUtc)
            .ThenBy(item => item.Id)
            .ToArray();
        EnsurePricePeriodsDoNotOverlap(prices);
        _prices.Clear();
        _prices.AddRange(prices);
    }

    public void ReplaceImages(IEnumerable<CatalogImage> images)
    {
        var replacement = CatalogImage.Order(images);
        _images.Clear();
        _images.AddRange(replacement);
    }

    private static void EnsurePricePeriodsDoNotOverlap(IReadOnlyList<CatalogPrice> prices)
    {
        for (var index = 1; index < prices.Count; index++)
        {
            var previous = prices[index - 1];
            var current = prices[index];
            if (previous.EffectiveToUtc is null || previous.EffectiveToUtc > current.EffectiveFromUtc)
                throw new CatalogConflictException(
                    "VARIANT_PRICE_PERIOD_OVERLAP",
                    "Price effective periods cannot overlap.");
        }
    }

    private static void EnsureValidSku(Sku sku)
    {
        try
        {
            if (new Sku(sku.Value) != sku)
                throw new ArgumentException("SKU must be canonical.", nameof(sku));
        }
        catch (ArgumentException error) when (error.ParamName != nameof(sku))
        {
            throw new ArgumentException("A valid canonical SKU is required.", nameof(sku), error);
        }
    }
}

public sealed record ProductQuote(
    Guid ProductId,
    Guid VariantId,
    string Sku,
    string DisplayName,
    Money UnitPrice,
    Guid PriceVersion,
    DateTimeOffset CalculatedAtUtc);
