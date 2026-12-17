using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace GiftHappens.Api.Infrastructure.Persistence;

internal static class DemoSeed
{
    private static readonly DateTimeOffset ObservedAt = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);

    private static readonly SeedItem[] Items =
    [
        new("espresso-01", "Espressokocher", "kitchen", "Espressokocher für die Herdplatte.", 39.90m, ["coffee", "cooking"]),
        new("coffee-scale-01", "Kaffeewaage", "kitchen", "Küchenwaage für die Kaffeezubereitung.", 29.50m, ["coffee", "cooking"]),
        new("coffee-machine-01", "Filterkaffeemaschine", "kitchen", "Kaffeemaschine für Papierfilter.", 80m, ["coffee", "coffee-machine"]),
        new("coffee-grinder-01", "Handkaffeemühle", "kitchen", "Manuelle Mühle für Kaffeebohnen.", 80.01m, ["coffee"]),
        new("coffee-carafe-01", "Kaffeekaraffe", "kitchen", "Glaskaraffe für Filterkaffee.", null, ["coffee"], "unknown"),
        new("coffee-cup-01", "Espressotassen", "kitchen", "Set mit zwei Tassen.", 24m, ["coffee"], "unavailable"),
        new("spice-01", "Gewürzset", "kitchen", "Drei Gewürzmischungen zum Kochen.", 28m, ["cooking", "food", "consumable"]),
        new("board-01", "Schneidebrett", "kitchen", "Schneidebrett aus Holz.", 44m, ["cooking", "practical"]),
        new("cookbook-01", "Kochbuch fürs Wochenende", "books", "Rezepte für ein gemeinsames Essen.", 32m, ["cooking", "books"]),
        new("socks-01", "Wandersocken", "clothing", "Ein Paar Socken zum Wandern.", 16m, ["hiking", "socks"]),
        new("bottle-01", "Trinkflasche", "outdoors", "Wiederverwendbare Flasche für unterwegs.", 25m, ["hiking", "practical"]),
        new("garden-01", "Kräuteranzuchtset", "garden", "Saatgut und Anzuchttöpfe für Küchenkräuter.", 22m, ["garden", "cooking"]),
        new("puzzle-01", "Bergpanorama-Puzzle", "games", "Puzzle mit einem Bergmotiv.", 26m, ["games", "hiking"]),
        new("cards-01", "Kartenspiel", "games", "Kurzes Kartenspiel für mehrere Personen.", 19m, ["games"]),
        new("tea-01", "Tee-Probierbox", "food", "Auswahl verschiedener loser Tees.", 23m, ["tea", "food", "consumable"]),
        new("notebook-01", "Zeichenskizzenbuch", "stationery", "Skizzenbuch mit unbedrucktem Papier.", 14m, ["drawing", "practical"]),
    ];

    public static void Apply(GiftDbContext db)
    {
        AddMissing(db, db.Products.Where(product => product.IsDemo).Select(product => product.Id).ToHashSet(),
            db.PriceObservations.Where(price => price.IsDemo).Select(price => price.Id).ToHashSet());
        db.SaveChanges();
    }

    public static async Task ApplyAsync(GiftDbContext db, CancellationToken ct)
    {
        var productIds = await db.Products.Where(product => product.IsDemo).Select(product => product.Id).ToListAsync(ct);
        var priceIds = await db.PriceObservations.Where(price => price.IsDemo).Select(price => price.Id).ToListAsync(ct);
        AddMissing(db, productIds.ToHashSet(), priceIds.ToHashSet());
        await db.SaveChangesAsync(ct);
    }

    private static void AddMissing(GiftDbContext db, HashSet<Guid> products, HashSet<Guid> observations)
    {
        for (var i = 0; i < Items.Length; i++)
        {
            var item = Items[i];
            var productId = new Guid(i + 1, 0, 0, new byte[8]);
            if (!products.Contains(productId))
            {
                db.Products.Add(new Product
                {
                    Id = productId, Provider = "demo", ExternalId = item.Id, Title = item.Title,
                    Description = item.Description, Category = item.Category, IsDemo = true,
                    AttributesJson = JsonSerializer.Serialize(item.Terms), Availability = item.Availability,
                    UpdatedAt = ObservedAt,
                });
            }

            if (item.Price is not { } price)
                continue;

            var currentId = new Guid(i + 1, 1, 0, new byte[8]);
            if (!observations.Contains(currentId))
                db.PriceObservations.Add(Observation(currentId, productId, price, ObservedAt));

            var pastId = new Guid(i + 1, 2, 0, new byte[8]);
            if (!observations.Contains(pastId))
                db.PriceObservations.Add(Observation(pastId, productId, price + 2m, ObservedAt.AddDays(-14)));
        }
    }

    private static PriceObservation Observation(Guid id, Guid productId, decimal price, DateTimeOffset observedAt) =>
        new()
        {
            Id = id, ProductId = productId, PriceChf = price, ObservedAt = observedAt, Source = "demo", IsDemo = true,
        };

    private sealed record SeedItem(
        string Id, string Title, string Category, string Description, decimal? Price, string[] Terms,
        string Availability = "available");
}
