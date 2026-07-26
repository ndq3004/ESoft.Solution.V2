namespace ESoft.Commerce.Primitives;

public readonly record struct Currency
{
    private static readonly IReadOnlyDictionary<string, int> NonStandardScales =
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["BHD"] = 3,
            ["JOD"] = 3,
            ["KWD"] = 3,
            ["OMR"] = 3,
            ["TND"] = 3,
            ["JPY"] = 0,
            ["KRW"] = 0,
            ["VND"] = 0
        };

    public Currency(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        var normalized = code.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || normalized.Any(character => character is < 'A' or > 'Z'))
            throw new ArgumentException("Currency must be a three-letter ISO 4217 code.", nameof(code));
        Code = normalized;
    }

    public string Code { get; }
    public int DecimalPlaces => NonStandardScales.GetValueOrDefault(Code, 2);
    public override string ToString() => Code;
    public static implicit operator Currency(string code) => new(code);
}
