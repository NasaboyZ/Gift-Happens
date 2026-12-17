using System.Text.Json;
using GiftHappens.Api.Features.Recommendations;

namespace GiftHappens.Api.Infrastructure.AI;

internal sealed class FakeGiftAi : IGiftAi
{
    public Task<string> ExtractIntentAsync(string query, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(JsonSerializer.Serialize(DemoIntentParser.Parse(query), GiftIntentExtractor.IntentJson));
    }
}
