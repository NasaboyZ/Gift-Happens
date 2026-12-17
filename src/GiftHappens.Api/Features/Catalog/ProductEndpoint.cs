using GiftHappens.Domain.Gifts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GiftHappens.Api.Features.Catalog;

internal static class ProductEndpoint
{
    public static void MapProducts(this IEndpointRouteBuilder routes)
    {
        var products = routes.MapGroup("/api/v1/products").WithTags("Katalog");
        products.MapGet("/{id}", GetProductAsync);
        products.MapGet("", GetBatchAsync);
    }

    private static async Task<Results<Ok<ProductDto>, ProblemHttpResult>> GetProductAsync(
        string id, ICatalogProvider provider, CancellationToken ct)
    {
        if (!ProductKey.TryParse(id, out var key))
            return InvalidIds();

        var product = await provider.GetProductAsync(key, ct);
        return product is not null
            ? TypedResults.Ok(ProductDto.From(product))
            : TypedResults.Problem(title: "Das Produkt wurde nicht gefunden.", statusCode: 404);
    }

    private static async Task<Results<Ok<ProductBatch>, ProblemHttpResult>> GetBatchAsync(
        string? ids, ICatalogProvider provider, CancellationToken ct)
    {
        var values = ids?.Split(',', 51);
        if (values is null || values.Length > 50)
            return InvalidIds();

        var keys = new List<ProductKey>(values.Length);
        foreach (var value in values)
        {
            if (!ProductKey.TryParse(value, out var key))
                return InvalidIds();

            keys.Add(key);
        }

        var uniqueKeys = keys.Distinct().ToArray();
        var products = (await provider.GetProductsAsync(uniqueKeys, ct))
            .GroupBy(product => product.Key)
            .ToDictionary(group => group.Key, group => group.First());
        var items = new List<ProductDto>();
        var missing = new List<string>();
        foreach (var key in uniqueKeys)
        {
            if (products.TryGetValue(key, out var product))
                items.Add(ProductDto.From(product));
            else
                missing.Add(key.ToString());
        }

        return TypedResults.Ok(new ProductBatch(items, missing));
    }

    private static ProblemHttpResult InvalidIds() =>
        TypedResults.Problem(title: "Gib bis zu 50 gültige Produkt-IDs an.", statusCode: 400);
}

internal sealed record ProductBatch(IReadOnlyList<ProductDto> Items, IReadOnlyList<string> MissingIds);

internal sealed record ProductDto(
    string Id, string Title, string? Brand, string Category, string Description, int? PriceRappen,
    string? Currency, DateTimeOffset? PriceObservedAt, string Availability, string Provider, DateTimeOffset UpdatedAt,
    string? RetailerUrl, string? ImageUrl, bool IsDemo)
{
    public static ProductDto From(ProductCandidate product) =>
        new(product.Key.ToString(), product.Title, product.Brand, product.Category, product.Description,
            product.Price?.ToRappen(), product.Price?.Currency, product.PriceObservedAt,
            product.Availability.ToString().ToLowerInvariant(), product.Key.Provider, product.UpdatedAt,
            RetailerUrl: null, ImageUrl: null, product.IsDemo);
}
