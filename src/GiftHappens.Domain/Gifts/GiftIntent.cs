namespace GiftHappens.Domain.Gifts;

public sealed record GiftIntent(
    string? Recipient, string? Occasion, IReadOnlyList<string> Interests, IReadOnlyList<string> Preferences,
    IReadOnlyList<string> Exclusions, IReadOnlyList<string> Possessions, Money? MaxBudget, Money? SuggestedBudget,
    IReadOnlyList<string> SearchTerms, IReadOnlyList<string> Characteristics, string Language);
