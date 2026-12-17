using GiftHappens.Domain.Gifts;

namespace GiftHappens.Domain.Tests;

public sealed class RecommendationPolicyTests
{
    [Fact]
    public void StrictBudgetAndExclusionsTakePrecedenceOverRelevance()
    {
        var intent = CreateIntent(8000, ["socks"], ["coffee-machine"]);
        var exactCap = Candidate("exact", 8000, ["coffee"]);

        var result = RecommendationPolicy.Select(intent,
        [
            exactCap,
            exactCap,
            Candidate("over", 8001, ["coffee"]),
            Candidate("unknown-price", null, ["coffee"]),
            Candidate("excluded", 2000, ["coffee", "socks"]),
            Candidate("owned", 2000, ["coffee", "coffee-machine"]),
            Candidate("unavailable", 2000, ["coffee"], ProductAvailability.Unavailable),
            Candidate("unrelated", 2000, ["garden"]),
        ]);

        Assert.Equal(exactCap, Assert.Single(result.Items));
    }

    [Fact]
    public void DeterministicRankingUsesMatchesThenPriceThenId()
    {
        var result = RecommendationPolicy.Select(CreateIntent(null, [], []),
        [
            Candidate("b", 1000, ["coffee"]),
            Candidate("a", 1000, ["coffee"]),
            Candidate("two-matches", 9900, ["coffee", "cooking"]),
            Candidate("no-price", null, ["cooking"], ProductAvailability.Unknown),
        ]);

        Assert.Equal(["two-matches", "a", "b", "no-price"],
            result.Items.Select(product => product.Key.ExternalId).ToArray());
    }

    [Fact]
    public void ConflictingDuplicateCannotBypassStrictBudget()
    {
        var result = RecommendationPolicy.Select(CreateIntent(5000, [], []),
            [Candidate("same", 3500, ["coffee"]), Candidate("same", 6000, ["coffee"])]);

        Assert.Empty(result.Items);
    }

    private static GiftIntent CreateIntent(int? cap, string[] exclusions, string[] possessions) =>
        new(null, null, ["coffee", "cooking"], [], exclusions, possessions, BudgetPolicy.FromRappen(cap), null,
            ["coffee", "cooking"], [], "de-CH");

    private static ProductCandidate Candidate(string id, int? rappen, string[] tags,
        ProductAvailability availability = ProductAvailability.Available)
    {
        Assert.True(ProductKey.TryParse($"demo:{id}", out var key));
        return new ProductCandidate(key, id, null, "kitchen", "", tags,
            rappen is { } amount ? Money.FromRappen(amount) : null, DateTimeOffset.UnixEpoch,
            availability, DateTimeOffset.UnixEpoch, true);
    }
}
