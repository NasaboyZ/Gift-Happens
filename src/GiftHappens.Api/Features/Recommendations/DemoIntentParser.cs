using System.Globalization;
using System.Text.RegularExpressions;
using GiftHappens.Domain.Gifts;

namespace GiftHappens.Api.Features.Recommendations;

internal static class DemoIntentParser
{
    internal static readonly Dictionary<string, Regex> Terms = Patterns(
        ("coffee-machine", @"kaffeemaschine[n]?|espressomaschine[n]?|coffee (?:maker|machine)s?"),
        ("coffee", @"kaffee|coffee|espresso"),
        ("cooking", @"koch(?:t|en|e|buch)|k[oö]chen?[^\W\d_]*|cook(?:s|ing)?"),
        ("books", @"b[uü]ch(?:er|ern)|buch|book[s]?|lesen|reading"),
        ("hiking", @"wander(?:t|n|ung)|hik(?:e|ing)"),
        ("socks", @"(?:wander)?socken?|socks?"),
        ("garden", @"garten|gärtnern|kräuter|garden(?:ing)?"),
        ("games", @"spiele[n]?|spiel|kartenspiel[e]?|puzzles?|games?"),
        ("tea", @"tee|tea"),
        ("food", @"essen|food|gewürze?|spices?|schokolade|chocolate"),
        ("drawing", @"zeichn(?:en|et)|skizzieren|drawing"),
        ("alcohol", @"alkohol|alcohol|bier|beer|wein|wine"),
        ("practical", @"praktisch\w*|nützlich\w*|practical|useful"),
        ("consumable", @"verbrauchbar\w*|zum verbrauchen|consumable"),
        ("personal", @"persönlich\w*|personal(?:ised|ized)?"),
        ("last-minute", @"last[ -]minute|heute noch|sofort|today"));

    internal static readonly Dictionary<string, Regex> Recipients = Patterns(
        ("father", @"vater|papa|father|dad"), ("mother", @"mutter|mama|mother|mom|mum"),
        ("partner", @"partner(?:in)?"), ("friend", @"freund(?:in)?|friend"),
        ("colleague", @"kolleg(?:e|in|en)|colleague"));

    internal static readonly Dictionary<string, Regex> Occasions = Patterns(
        ("birthday", @"geburtstag|birthday"), ("christmas", @"weihnachten|christmas"),
        ("secret-santa", @"wichteln|secret santa"), ("thank-you", @"dankeschön|thank you"));

    private static readonly string[] Preferences = ["practical", "consumable", "personal"];
    private static readonly string[] Characteristics = ["practical", "consumable", "personal", "last-minute"];
    private const string ClauseEnd = @"(?=[.!?;\n]|,\s*(?:er|sie|ich|he|she|my|mein\w*|das budget)\b|\b(?:aber|sondern|dafür|but|instead)\b|\z)";
    private static readonly Regex Exclusion = Pattern(
        @"\b(?:kein(?:e|en|em|es|er)?|ohne|ausser|no|without|exclude|not)\s+(?<items>.+?)" + ClauseEnd);
    private static readonly Regex Possession = Pattern(
        @"\b(?:(?:hat|haben)\s+(?:er\s+|sie\s+)?(?:bereits|schon)|besitzt(?:\s+(?:bereits|schon))?|already\s+(?:owns?|has|have))\s+(?<items>.+?)" + ClauseEnd);
    private static readonly Regex ItemSeparator = Pattern(@"\s*(?:,|\bund\b|\boder\b|\band\b|\bor\b)\s*");
    private static readonly Regex Budget = Pattern(
        @"\b(?<kind>nicht mehr als|no more than|unter|weniger als|less than|under|bis(?: zu)?|höchstens|maximal|max(?:imum)?(?:\s+budget)?|budget)(?:\s+(?:ist|von|is|of))?\s*[:=]?\s*(?:CHF\s*)?(?<amount>-?\d+(?:[.,'’]\d+)*)");
    private static readonly Regex English = Pattern(@"\b(?:my|looking|likes|gift|father|mother|already|no)\b");
    private static readonly Regex UnresolvedNegation = Pattern(@"\b(?:nicht|not)\b(?!\s+(?:nur|only)\b)");

    public static IntentDraft Parse(string query)
    {
        var exclusions = ReadConstraints(Budget.Replace(query, " "), Exclusion);
        var possessions = ReadConstraints(exclusions.PositiveText, Possession);
        var wanted = Matches(possessions.PositiveText, Terms).Except(exclusions.Terms).Except(possessions.Terms).ToArray();
        var (budget, invalidBudget) = ReadBudget(query);
        var interests = wanted.Except(Characteristics).ToArray();
        var unresolvedConstraints = exclusions.Unknown || possessions.Unknown ||
            UnresolvedNegation.IsMatch(possessions.PositiveText);
        return new IntentDraft(
            Matches(query, Recipients).FirstOrDefault(), Matches(query, Occasions).FirstOrDefault(),
            interests, wanted.Intersect(Preferences).ToArray(), exclusions.Terms, possessions.Terms,
            budget, wanted, wanted.Intersect(Characteristics).ToArray(), English.IsMatch(query) ? "en" : "de-CH",
            unresolvedConstraints ? "constraints" : invalidBudget ? "budget" : null);
    }

    private static (string PositiveText, string[] Terms, bool Unknown) ReadConstraints(string query, Regex rule)
    {
        var terms = new HashSet<string>(StringComparer.Ordinal);
        var unknown = false;
        var positive = rule.Replace(query, match =>
        {
            foreach (var item in ItemSeparator.Split(match.Groups["items"].Value))
            {
                if (string.IsNullOrWhiteSpace(item))
                    continue;

                var known = Matches(item, Terms);
                unknown |= known.Length == 0;
                terms.UnionWith(known);
            }

            return " ";
        });

        return (positive, terms.ToArray(), unknown);
    }

    private static (int? Rappen, bool Ambiguous) ReadBudget(string text)
    {
        int? budget = null;
        foreach (Match match in Budget.Matches(text))
        {
            if (!decimal.TryParse(match.Groups["amount"].Value.Replace(',', '.'),
                    NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var chf) ||
                chf <= 0 || chf > BudgetPolicy.MaximumRappen / 100m || decimal.Round(chf, 2) != chf)
                return (null, true);

            var rappen = Money.FromAmount(chf, Money.SwissFranc).ToRappen();
            if (match.Groups["kind"].Value.ToLowerInvariant() is "unter" or "weniger als" or "less than" or "under")
                rappen--;

            if (rappen < 1 || (budget is { } previous && previous != rappen))
                return (null, true);

            budget = rappen;
        }
        return (budget, false);
    }

    private static string[] Matches(string text, Dictionary<string, Regex> vocabulary)
    {
        var matches = vocabulary.SelectMany(entry => entry.Value.Matches(text)
            .Select(match => new { Term = entry.Key, Start = match.Index, End = match.Index + match.Length })).ToArray();
        return matches.Where(match => !matches.Any(other =>
                other.Start <= match.Start && other.End >= match.End &&
                (other.Start < match.Start || other.End > match.End)))
            .Select(match => match.Term).Distinct().ToArray();
    }

    private static Dictionary<string, Regex> Patterns(params (string Key, string Pattern)[] items) =>
        items.ToDictionary(item => item.Key, item => Pattern($@"\b(?:{item.Pattern})\b"), StringComparer.Ordinal);

    private static Regex Pattern(string expression) =>
        new(expression, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
}
