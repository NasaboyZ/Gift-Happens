using GiftHappens.Domain.Gifts;

namespace GiftHappens.Api.Features.Catalog;

[Flags]
public enum CatalogCapabilities
{
    ProductLookup = 1,
    ProductLinks = 2,
    Images = 4,
    PriceHistory = 8,
    Persistence = 16,
}

public sealed record CatalogSearch(IReadOnlyList<string> Terms, string? Category = null, Money? MaxPrice = null);

public interface ICatalogProvider
{
    bool IsDemo { get; }
    CatalogCapabilities Capabilities { get; }
    Task<IReadOnlyList<ProductCandidate>> SearchAsync(CatalogSearch search, int limit, CancellationToken ct);
    Task<ProductCandidate?> GetProductAsync(ProductKey key, CancellationToken ct);
    Task<IReadOnlyList<ProductCandidate>> GetProductsAsync(IReadOnlyList<ProductKey> keys, CancellationToken ct);
}
