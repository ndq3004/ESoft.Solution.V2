namespace ESoft.Commerce.Primitives;

public static class CommerceRounding
{
    public const MidpointRounding Mode = MidpointRounding.AwayFromZero;

    public static decimal Round(decimal amount, Currency currency) =>
        decimal.Round(amount, currency.DecimalPlaces, Mode);
}
