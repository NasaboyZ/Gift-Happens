using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GiftHappens.Api.Features.Catalog;
using GiftHappens.Domain.Gifts;
using Microsoft.Extensions.DependencyInjection;

namespace GiftHappens.Api.Tests;

[Collection("PostgreSQL")]
public sealed class CatalogEndpointsTests(PostgresFixture postgres)
{
    [Fact]
    public async Task DetailReturnsNormalizedDemoEvidence()
    {
        using var factory = postgres.CreateApi();
        using var client = factory.CreateClient();

        var product = await client.GetFromJsonAsync<JsonElement>("/api/v1/products/demo%3Aespresso-01");

        Assert.Equal("demo:espresso-01", product.GetProperty("id").GetString());
        Assert.Equal(3990, product.GetProperty("priceRappen").GetInt32());
        Assert.Equal("CHF", product.GetProperty("currency").GetString());
        Assert.True(product.GetProperty("isDemo").GetBoolean());
        Assert.Equal(JsonValueKind.Null, product.GetProperty("retailerUrl").ValueKind);
        Assert.False(product.TryGetProperty("externalId", out _));
    }

    [Fact]
    public async Task BatchReturnsOneEntryPerIdAndReportsMissingIds()
    {
        using var factory = postgres.CreateApi();
        using var client = factory.CreateClient();

        var batch = await client.GetFromJsonAsync<JsonElement>(
            "/api/v1/products?ids=demo:espresso-01,demo:absent,demo:espresso-01");

        Assert.Single(batch.GetProperty("items").EnumerateArray());
        Assert.Equal("demo:absent", Assert.Single(batch.GetProperty("missingIds").EnumerateArray()).GetString());
    }

    [Theory]
    [InlineData("/api/v1/products/demo:absent", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/products/bad-id", HttpStatusCode.BadRequest)]
    [InlineData("/api/v1/products?ids=demo:espresso-01,,demo:absent", HttpStatusCode.BadRequest)]
    public async Task InvalidAndMissingIdsReturnProblemDetails(string path, HttpStatusCode status)
    {
        using var factory = postgres.CreateApi();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ProductEndpointsAreInOpenApi()
    {
        using var factory = postgres.CreateApi();
        using var client = factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        Assert.True(document.GetProperty("paths").TryGetProperty("/api/v1/products/{id}", out _));
    }

    [Fact]
    public async Task SearchFiltersTagsCategoryAndKnownPricesBeforeLimitingResults()
    {
        using var factory = postgres.CreateApi();
        using var scope = factory.Services.CreateScope();
        var catalog = scope.ServiceProvider.GetRequiredService<ICatalogProvider>();
        var search = new CatalogSearch(["coffee"], "kitchen", Money.FromRappen(8000));

        var products = await catalog.SearchAsync(search, 30, CancellationToken.None);
        var limited = await catalog.SearchAsync(search, 1, CancellationToken.None);

        Assert.Equal(["coffee-machine-01", "coffee-scale-01", "espresso-01"],
            products.Select(product => product.Key.ExternalId).ToArray());
        Assert.Equal(products[0].Key, Assert.Single(limited).Key);
    }
}
