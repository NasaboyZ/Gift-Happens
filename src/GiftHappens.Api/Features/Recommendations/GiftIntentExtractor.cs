using System.Text.Json;
using System.Text.Json.Serialization;
using GiftHappens.Api.Infrastructure.AI;
using GiftHappens.Domain.Gifts;
using Microsoft.Extensions.Options;

namespace GiftHappens.Api.Features.Recommendations;

internal sealed class GiftIntentExtractor(IGiftAi ai, IOptions<GiftAiOptions> options)
{
    internal static readonly JsonSerializerOptions IntentJson = new(JsonSerializerDefaults.Web)
    {
        MaxDepth = 6,
        AllowDuplicateProperties = false,
        PropertyNameCaseInsensitive = false,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public async Task<IntentExtraction> ExtractAsync(string query, Money? explicitBudget, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var fallback = DemoIntentParser.Parse(query);
        var draft = await ReadDraftAsync(query, ct);
        var valid = draft is not null && draft.IsValid() &&
            !fallback.Exclusions.Except(draft.Exclusions).Any() &&
            !fallback.Possessions.Except(draft.Possessions).Any();
        var selected = valid ? draft! : fallback;
        var excluded = selected.Exclusions.Concat(selected.Possessions).ToHashSet(StringComparer.Ordinal);
        var searchTerms = selected.SearchTerms.Concat(selected.Interests).Concat(selected.Preferences)
            .Concat(selected.Characteristics).Where(term => !excluded.Contains(term)).Distinct().Take(12).ToArray();
        var intent = new GiftIntent(
            selected.Recipient, selected.Occasion, selected.Interests.Except(excluded).ToArray(),
            selected.Preferences.Except(excluded).ToArray(), selected.Exclusions, selected.Possessions, explicitBudget,
            explicitBudget is null ? BudgetPolicy.FromRappen(selected.SuggestedBudgetRappen) : null,
            searchTerms, selected.Characteristics.Except(excluded).ToArray(), selected.Language);

        var reason = fallback.Clarification ?? selected.Clarification;
        var question = reason switch
        {
            "constraints" => "Was soll auf keinen Fall infrage kommen oder ist schon vorhanden?",
            "budget" when explicitBudget is null => "Welches maximale Budget in CHF meinst du?",
            _ when searchTerms.Length == 0 => "Was macht die Person gern oder was für ein Geschenk suchst du?",
            _ => null,
        };
        return new IntentExtraction(intent, question, !valid);
    }

    private async Task<IntentDraft?> ReadDraftAsync(string query, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMilliseconds(options.Value.IntentTimeoutMilliseconds));
        try
        {
            var json = await ai.ExtractIntentAsync(query, timeout.Token).WaitAsync(timeout.Token);
            ct.ThrowIfCancellationRequested();
            return json is { Length: <= 4096 } ? JsonSerializer.Deserialize<IntentDraft>(json, IntentJson) : null;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception exception) when (exception is JsonException or HttpRequestException or TimeoutException)
        {
            return null;
        }
    }
}

internal sealed record IntentExtraction(GiftIntent Intent, string? Question, bool Degraded);

internal sealed record IntentDraft(
    string? Recipient, string? Occasion, string[] Interests, string[] Preferences, string[] Exclusions,
    string[] Possessions, int? SuggestedBudgetRappen, string[] SearchTerms, string[] Characteristics,
    string Language, string? Clarification)
{
    public bool IsValid() =>
        (Recipient is null || DemoIntentParser.Recipients.ContainsKey(Recipient)) &&
        (Occasion is null || DemoIntentParser.Occasions.ContainsKey(Occasion)) &&
        Language is "de-CH" or "en" &&
        Clarification is null or "constraints" or "budget" &&
        SuggestedBudgetRappen is null or >= 1 and <= BudgetPolicy.MaximumRappen &&
        IsValidList(Interests) && IsValidList(Preferences) && IsValidList(Exclusions) &&
        IsValidList(Possessions) && IsValidList(SearchTerms) && IsValidList(Characteristics);

    private static bool IsValidList(string[]? values) =>
        values is { Length: <= 16 } && values.All(value => value is not null && DemoIntentParser.Terms.ContainsKey(value)) &&
        values.Distinct(StringComparer.Ordinal).Count() == values.Length;
}
