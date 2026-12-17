namespace GiftHappens.Domain.Gifts;

public static class BudgetPolicy
{
    public const int MaximumRappen = 100_000;

    public static Money? FromRappen(int? rappen)
    {
        if (rappen is null)
            return null;

        if (rappen is < 1 or > MaximumRappen)
            throw new ArgumentOutOfRangeException(nameof(rappen));

        return Money.FromRappen(rappen.Value);
    }

    public static bool Allows(Money? price, Money? cap) =>
        cap is null || price is { } knownPrice && knownPrice.Amount <= cap.Value.Amount;
}
