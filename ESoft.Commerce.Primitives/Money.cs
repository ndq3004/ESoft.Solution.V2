namespace ESoft.Commerce.Primitives;

public readonly record struct Money
{
    public Money(decimal amount, Currency currency)
    {
        Currency = currency;
        Amount = CommerceRounding.Round(amount, currency);
    }

    public decimal Amount { get; }
    public Currency Currency { get; }

    public static Money Zero(Currency currency) => new(0, currency);

    public static Money operator +(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(left.Amount + right.Amount, left.Currency);
    }

    public static Money operator -(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(left.Amount - right.Amount, left.Currency);
    }

    public static Money operator *(Money money, int quantity) =>
        new(money.Amount * quantity, money.Currency);

    public Money Min(Money other)
    {
        EnsureSameCurrency(this, other);
        return Amount <= other.Amount ? this : other;
    }

    private static void EnsureSameCurrency(Money left, Money right)
    {
        if (left.Currency != right.Currency)
            throw new InvalidOperationException(
                $"Cannot calculate money in {left.Currency} and {right.Currency}.");
    }
}
