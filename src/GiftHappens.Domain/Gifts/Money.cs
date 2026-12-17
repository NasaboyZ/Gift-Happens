namespace GiftHappens.Domain.Gifts;

public readonly record struct Money
{
    public const string SwissFranc = "CHF";

    private Money(decimal amount) => Amount = amount;

    public decimal Amount { get; }
    public string Currency => SwissFranc;

    public static Money FromAmount(decimal amount, string currency)
    {
        if (currency != SwissFranc)
            throw new ArgumentException("Only CHF is supported.", nameof(currency));

        if (amount < 0 || amount > int.MaxValue / 100m || decimal.Round(amount, 2) != amount)
            throw new ArgumentException("The amount must be representable in whole rappen.", nameof(amount));

        return new Money(amount);
    }

    public static Money FromRappen(int rappen) => FromAmount(rappen / 100m, SwissFranc);

    public int ToRappen() => checked((int)(Amount * 100));
}
