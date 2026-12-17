namespace GiftHappens.Api.Infrastructure.AI;

public interface IGiftAi
{
    Task<string> ExtractIntentAsync(string query, CancellationToken ct);
}

internal sealed class GiftAiOptions
{
    public int IntentTimeoutMilliseconds { get; init; } = 3000;
}
