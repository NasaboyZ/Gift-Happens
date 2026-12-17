using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace GiftHappens.Domain.Gifts;

public sealed partial record ProductKey
{
    private ProductKey(string provider, string externalId) => (Provider, ExternalId) = (provider, externalId);

    public string Provider { get; }
    public string ExternalId { get; }

    public static bool TryParse(string? value, [NotNullWhen(true)] out ProductKey? key)
    {
        key = null;
        if (value is null || value.Length > 97 || !ValidKey().IsMatch(value))
            return false;

        var separator = value.IndexOf(':');
        key = new ProductKey(value[..separator], value[(separator + 1)..]);
        return true;
    }

    public override string ToString() => $"{Provider}:{ExternalId}";

    [GeneratedRegex(@"\A[a-z][a-z0-9-]{0,15}:[a-zA-Z0-9][a-zA-Z0-9_-]{0,79}\z")]
    private static partial Regex ValidKey();
}

public enum ProductAvailability { Unknown, Available, Unavailable }

public sealed record ProductCandidate(
    ProductKey Key, string Title, string? Brand, string Category, string Description, IReadOnlyList<string> Attributes,
    Money? Price, DateTimeOffset? PriceObservedAt, ProductAvailability Availability, DateTimeOffset UpdatedAt,
    bool IsDemo);
