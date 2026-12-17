using GiftHappens.Domain.Gifts;

namespace GiftHappens.Domain.Tests;

public sealed class MoneyTests
{
    [Fact]
    public void RappenRoundTripIsExact()
    {
        var money = Money.FromRappen(3990);

        Assert.Equal(39.90m, money.Amount);
        Assert.Equal("CHF", money.Currency);
        Assert.Equal(3990, money.ToRappen());
    }

    [Theory]
    [InlineData("-0.01", "CHF")]
    [InlineData("0.001", "CHF")]
    [InlineData("21474836.48", "CHF")]
    [InlineData("10", "EUR")]
    public void InvalidMoneyIsRejected(string value, string currency)
    {
        var amount = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentException>(() => Money.FromAmount(amount, currency));
    }

    [Fact]
    public void BudgetIncludesTheCapAndRequiresAKnownPrice()
    {
        var cap = BudgetPolicy.FromRappen(8000);

        Assert.True(BudgetPolicy.Allows(Money.FromRappen(8000), cap));
        Assert.False(BudgetPolicy.Allows(Money.FromRappen(8001), cap));
        Assert.False(BudgetPolicy.Allows(null, cap));
        Assert.True(BudgetPolicy.Allows(null, null));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(100001)]
    public void InvalidBudgetIsRejected(int rappen)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BudgetPolicy.FromRappen(rappen));
    }
}
