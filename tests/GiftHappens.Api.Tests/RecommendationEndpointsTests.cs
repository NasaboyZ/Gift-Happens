using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GiftHappens.Api.Infrastructure.AI;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GiftHappens.Api.Tests;

[Collection("PostgreSQL")]
public sealed class RecommendationEndpointsTests(PostgresFixture postgres)
{
    [Fact]
    public async Task ExtractsIntentAndUsesExplicitBudgetAndPossessions()
    {
        using var factory = postgres.CreateApi();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/recommendations", new
        {
            Query = "Mein Vater hat Geburtstag und liebt Kaffee. Er hat schon eine Kaffeemaschine. Bitte keine Socken. Mein Budget ist CHF 150.",
            MaxBudgetRappen = 3990,
        });

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        var intent = result.GetProperty("intent");
        Assert.Equal("father", intent.GetProperty("recipient").GetString());
        Assert.Equal("birthday", intent.GetProperty("occasion").GetString());
        Assert.Equal("coffee", Assert.Single(intent.GetProperty("interests").EnumerateArray()).GetString());
        Assert.Equal("socks", Assert.Single(intent.GetProperty("exclusions").EnumerateArray()).GetString());
        Assert.Equal("coffee-machine", Assert.Single(intent.GetProperty("possessions").EnumerateArray()).GetString());
        Assert.Equal("de-CH", intent.GetProperty("language").GetString());
        Assert.Equal(3990, intent.GetProperty("maxBudgetRappen").GetInt32());
        Assert.Equal(JsonValueKind.Null, intent.GetProperty("suggestedBudgetRappen").ValueKind);

        Assert.Equal("results", result.GetProperty("status").GetString());
        string[] ids = result.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("product").GetProperty("id").GetString()!).ToArray();
        Assert.Equal(["demo:coffee-scale-01", "demo:espresso-01"], ids);
    }

    [Fact]
    public async Task InferredTentativeBudgetDoesNotBecomeAStrictCap()
    {
        using var factory = postgres.CreateApi();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/recommendations", new
        {
            Query = "My father likes coffee and already owns a coffee machine. My maximum budget is CHF 25.",
        });

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        var intent = result.GetProperty("intent");
        Assert.Equal("en", intent.GetProperty("language").GetString());
        Assert.Equal(2500, intent.GetProperty("suggestedBudgetRappen").GetInt32());
        Assert.Equal(JsonValueKind.Null, intent.GetProperty("maxBudgetRappen").ValueKind);
        Assert.Contains(result.GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("product").GetProperty("id").GetString() == "demo:espresso-01");
        Assert.DoesNotContain(result.GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("product").GetProperty("id").GetString() == "demo:coffee-machine-01");
    }

    [Theory]
    [InlineData("Ein Geschenk für jemanden.", null, "clarify")]
    [InlineData("Mein Vater liebt Kaffee, bitte keine Tontiere.", 8000, "clarify")]
    [InlineData("Mein Vater wandert gerne. Socken will er nicht.", 8000, "clarify")]
    [InlineData("Mein Vater mag Kaffee, keine Socken und keinen Alkohol.", 1, "noMatch")]
    public async Task ClarifiesUnclearConstraintsAndAllowsNoMatch(string prompt, int? cap, string status)
    {
        using var factory = postgres.CreateApi();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/recommendations", new { Query = prompt, MaxBudgetRappen = cap });

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, result.GetProperty("status").GetString());
        Assert.Empty(result.GetProperty("items").EnumerateArray());
        if (status == "clarify")
            Assert.False(string.IsNullOrWhiteSpace(result.GetProperty("question").GetString()));
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("Kaffee", 100001)]
    [InlineData("Kaffee", 0)]
    public async Task InvalidRequestsReturnProblemDetails(string prompt, int? cap)
    {
        using var factory = postgres.CreateApi();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/recommendations", new { Query = prompt, MaxBudgetRappen = cap });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("this is not JSON")]
    [InlineData("""
        {
          "recipient": "father", "occasion": null, "interests": ["hiking"],
          "preferences": [], "exclusions": [], "possessions": [],
          "suggestedBudgetRappen": 5000, "searchTerms": ["hiking"], "characteristics": [],
          "language": "de-CH", "clarification": null
        }
        """)]
    [InlineData("""
        {
          "recipient": "father", "occasion": null, "interests": ["hiking"],
          "preferences": [], "exclusions": ["socks"], "possessions": [],
          "suggestedBudgetRappen": 5000, "searchTerms": ["hiking"], "characteristics": [],
          "language": "de-CH", "clarification": null, "privateProfile": "untrusted"
        }
        """)]
    public async Task InvalidAiOutputFallsBackWithExplicitExclusion(string modelJson)
    {
        using var factory = postgres.CreateApi();
        using var overridden = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IGiftAi>(new TestAi(_ => Task.FromResult(modelJson)))));
        using var client = overridden.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/recommendations", new
        {
            Query = "Mein Vater wandert gern. Bitte keine Socken.",
            MaxBudgetRappen = 4000,
        });

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("degraded", result.GetProperty("status").GetString());
        Assert.Equal("socks", Assert.Single(result.GetProperty("intent").GetProperty("exclusions").EnumerateArray()).GetString());
        Assert.DoesNotContain(result.GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("product").GetProperty("id").GetString() == "demo:socks-01");
    }

    [Fact]
    public async Task IntentProviderTimeoutUsesFallbackAndCancelsTheProvider()
    {
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ai = new TestAi(async ct =>
        {
            using var registration = ct.Register(() => cancelled.TrySetResult());
            await Task.Delay(Timeout.Infinite, ct);
            return "{}";
        });
        using var factory = postgres.CreateApi();
        using var overridden = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(
                [new KeyValuePair<string, string?>("AI:IntentTimeoutMilliseconds", "50")]));
            builder.ConfigureTestServices(services => services.AddSingleton<IGiftAi>(ai));
        });
        using var client = overridden.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/recommendations", new { Query = "Kaffee", MaxBudgetRappen = 4000 });

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("degraded", result.GetProperty("status").GetString());
        await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(1));
    }

    private sealed class TestAi(Func<CancellationToken, Task<string>> extract) : IGiftAi
    {
        public Task<string> ExtractIntentAsync(string query, CancellationToken ct) => extract(ct);
    }
}
