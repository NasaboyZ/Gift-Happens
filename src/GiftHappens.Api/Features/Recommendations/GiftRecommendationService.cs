using GiftHappens.Api.Features.Catalog;
using GiftHappens.Domain.Gifts;

namespace GiftHappens.Api.Features.Recommendations;

internal sealed class GiftRecommendationService(GiftIntentExtractor extractor, ICatalogProvider catalog)
{
    public async Task<RecommendationResponse> RecommendAsync(string query, Money? budget, CancellationToken ct)
    {
        var extraction = await extractor.ExtractAsync(query, budget, ct);
        var intent = GiftIntentDto.From(extraction.Intent);
        if (extraction.Question is { } question)
            return new("clarify", intent, [], 0, catalog.IsDemo, question, Reason: null);

        var candidates = await catalog.SearchAsync(new CatalogSearch(extraction.Intent.SearchTerms), 30, ct);
        var selection = RecommendationPolicy.Select(extraction.Intent, candidates);
        if (selection.Items.Count == 0)
            return new("noMatch", intent, [], selection.ExcludedCount, catalog.IsDemo, Question: null,
                Reason: "Zu deinen Angaben gibt es im Demo-Katalog gerade kein passendes Geschenk.");

        var items = selection.Items.Select(product => Explain(product, budget)).ToArray();
        return new(extraction.Degraded ? "degraded" : "results", intent, items, selection.ExcludedCount,
            catalog.IsDemo, Question: null, Reason: null);
    }

    private static RecommendationItem Explain(ProductCandidate product, Money? budget)
    {
        var cautions = new List<string>(2);
        if (product.Availability == ProductAvailability.Unknown)
            cautions.Add("Die Verfügbarkeit ist unbekannt.");
        if (product.Price is null)
            cautions.Add("Im Demo-Katalog ist kein Preis hinterlegt.");

        var reason = budget is null
            ? "Passt zu deinen Angaben."
            : "Passt zu deinen Angaben und bleibt im Budget.";
        return new RecommendationItem(ProductDto.From(product), cautions.Count > 0 ? "caution" : "recommend",
            reason, "Könnte passen. Schon mal ein Anfang.", cautions.Count > 0 ? string.Join(' ', cautions) : null);
    }
}
