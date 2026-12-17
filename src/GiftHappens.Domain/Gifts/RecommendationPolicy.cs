namespace GiftHappens.Domain.Gifts;

public static class RecommendationPolicy
{
    public static RecommendationSelection Select(GiftIntent intent, IReadOnlyList<ProductCandidate> candidates)
    {
        var excludedTerms = intent.Exclusions.Concat(intent.Possessions).ToHashSet(StringComparer.Ordinal);
        var groups = candidates.GroupBy(product => product.Key).ToArray();
        var eligible = groups.Where(group => group.All(product =>
            product.Availability != ProductAvailability.Unavailable &&
            BudgetPolicy.Allows(product.Price, intent.MaxBudget) &&
            !excludedTerms.Contains(product.Category) &&
            !product.Attributes.Any(excludedTerms.Contains))).Select(group => group.First()).ToArray();

        var items = eligible.Select(product => new
            {
                Product = product,
                Score = 3 * intent.Interests.Intersect(product.Attributes, StringComparer.Ordinal).Count()
                    + intent.SearchTerms.Concat(intent.Preferences).Concat(intent.Characteristics)
                        .Except(intent.Interests, StringComparer.Ordinal)
                        .Intersect(product.Attributes, StringComparer.Ordinal).Count()
                    + (intent.Occasion is { } occasion && product.Attributes.Contains(occasion) ? 1 : 0),
            })
            .Where(match => match.Score > 0)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.Product.Price?.Amount ?? decimal.MaxValue)
            .ThenBy(match => match.Product.Key.ToString(), StringComparer.Ordinal)
            .Take(6)
            .Select(match => match.Product)
            .ToArray();

        return new RecommendationSelection(items, groups.Length - eligible.Length);
    }
}

public sealed record RecommendationSelection(IReadOnlyList<ProductCandidate> Items, int ExcludedCount);
