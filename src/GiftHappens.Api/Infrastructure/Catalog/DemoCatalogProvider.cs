using System.Text.Json;
using GiftHappens.Api.Features.Catalog;
using GiftHappens.Api.Infrastructure.Persistence;
using GiftHappens.Domain.Gifts;
using Microsoft.EntityFrameworkCore;

namespace GiftHappens.Api.Infrastructure.Catalog;

internal sealed class DemoCatalogProvider(GiftDbContext db) : ICatalogProvider
{
    public bool IsDemo => true;
    public CatalogCapabilities Capabilities => CatalogCapabilities.ProductLookup | CatalogCapabilities.Persistence;

    public Task<IReadOnlyList<ProductCandidate>> SearchAsync(CatalogSearch search, int limit, CancellationToken ct)
    {
        var terms = search.Terms.ToArray();
        var products = DemoProducts().Where(product => product.Availability != "unavailable");
        if (terms.Length > 0)
            products = products.Where(product => EF.Functions.JsonExistAny(product.AttributesJson, terms));
        if (search.Category is { } category)
            products = products.Where(product => product.Category == category);

        var matches = WithLatestPrice(products);
        if (search.MaxPrice is { } cap)
            matches = matches.Where(match => match.Price != null && match.Price.PriceChf <= cap.Amount);

        return MaterializeAsync(matches.OrderBy(match => match.Product.ExternalId).Take(Math.Clamp(limit, 0, 30)), ct);
    }

    public async Task<ProductCandidate?> GetProductAsync(ProductKey key, CancellationToken ct) =>
        (await GetProductsAsync([key], ct)).SingleOrDefault();

    public Task<IReadOnlyList<ProductCandidate>> GetProductsAsync(IReadOnlyList<ProductKey> keys, CancellationToken ct)
    {
        var ids = keys.Where(key => key.Provider == "demo").Select(key => key.ExternalId).ToArray();
        if (ids.Length == 0)
            return Task.FromResult<IReadOnlyList<ProductCandidate>>([]);

        return MaterializeAsync(WithLatestPrice(DemoProducts().Where(product => ids.Contains(product.ExternalId))), ct);
    }

    private IQueryable<Product> DemoProducts() =>
        db.Products.AsNoTracking().Where(product => product.IsDemo && product.Provider == "demo");

    private static IQueryable<ProductWithPrice> WithLatestPrice(IQueryable<Product> products) =>
        products.Select(product => new ProductWithPrice
        {
            Product = product,
            Price = product.Prices.Where(price => price.IsDemo && price.Source == "demo")
                .OrderByDescending(price => price.ObservedAt)
                .FirstOrDefault(),
        });

    private static async Task<IReadOnlyList<ProductCandidate>> MaterializeAsync(
        IQueryable<ProductWithPrice> query, CancellationToken ct)
    {
        var rows = await query.ToListAsync(ct);
        var products = new List<ProductCandidate>(rows.Count);
        foreach (var row in rows)
        {
            var product = row.Product;
            if (!ProductKey.TryParse($"{product.Provider}:{product.ExternalId}", out var key))
                continue;

            products.Add(new ProductCandidate(
                key, product.Title, product.Brand, product.Category, product.Description,
                JsonSerializer.Deserialize<string[]>(product.AttributesJson) ?? [],
                row.Price is { } observed ? Money.FromAmount(observed.PriceChf, Money.SwissFranc) : null,
                row.Price?.ObservedAt, product.Availability switch
                {
                    "available" => ProductAvailability.Available,
                    "unavailable" => ProductAvailability.Unavailable,
                    _ => ProductAvailability.Unknown,
                }, product.UpdatedAt, product.IsDemo));
        }

        return products;
    }

    private sealed class ProductWithPrice
    {
        public required Product Product { get; init; }
        public PriceObservation? Price { get; init; }
    }
}
