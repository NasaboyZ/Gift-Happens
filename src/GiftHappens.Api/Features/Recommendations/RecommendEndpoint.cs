using GiftHappens.Api.Features.Catalog;
using GiftHappens.Domain.Gifts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace GiftHappens.Api.Features.Recommendations;

internal static class RecommendEndpoint
{
    public static void MapRecommendations(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/v1/recommendations", RecommendAsync)
            .WithTags("Empfehlungen")
            .WithMetadata(new RequestSizeLimitAttribute(16 * 1024));

    private static async Task<Results<Ok<RecommendationResponse>, ProblemHttpResult>> RecommendAsync(
        RecommendationRequest request, GiftRecommendationService service, CancellationToken ct)
    {
        if (request.Query is not { Length: <= 1200 } query || string.IsNullOrWhiteSpace(query) ||
            request.MaxBudgetRappen is < 1 or > BudgetPolicy.MaximumRappen)
            return TypedResults.Problem(title: "Prüfe deine Anfrage und das maximale CHF-Budget.", statusCode: 400);

        return TypedResults.Ok(await service.RecommendAsync(query, BudgetPolicy.FromRappen(request.MaxBudgetRappen), ct));
    }
}

internal sealed record RecommendationRequest(string? Query, int? MaxBudgetRappen = null);

internal sealed record RecommendationResponse(
    string Status, GiftIntentDto Intent, IReadOnlyList<RecommendationItem> Items, int ExcludedCount,
    bool IsDemo, string? Question, string? Reason);

internal sealed record RecommendationItem(ProductDto Product, string Outcome, string Reason, string? Headline, string? Caution);

internal sealed record GiftIntentDto(
    string? Recipient, string? Occasion, IReadOnlyList<string> Interests, IReadOnlyList<string> Preferences,
    IReadOnlyList<string> Exclusions, IReadOnlyList<string> Possessions, int? MaxBudgetRappen, int? SuggestedBudgetRappen,
    IReadOnlyList<string> SearchTerms, IReadOnlyList<string> Characteristics, string Language)
{
    public static GiftIntentDto From(GiftIntent intent) =>
        new(intent.Recipient, intent.Occasion, intent.Interests, intent.Preferences, intent.Exclusions, intent.Possessions,
            intent.MaxBudget?.ToRappen(), intent.SuggestedBudget?.ToRappen(), intent.SearchTerms,
            intent.Characteristics, intent.Language);
}
