using Microsoft.EntityFrameworkCore;

namespace GiftHappens.Api.Infrastructure.Persistence;

public sealed class GiftDbContext(DbContextOptions<GiftDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<PriceObservation> PriceObservations => Set<PriceObservation>();

    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, postgres => postgres.CommandTimeout(5))
            .UseSeeding((context, _) => DemoSeed.Apply((GiftDbContext)context))
            .UseAsyncSeeding((context, _, ct) => DemoSeed.ApplyAsync((GiftDbContext)context, ct));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var products = modelBuilder.Entity<Product>();
        products.ToTable("products", table => table.HasCheckConstraint(
            "ck_products_availability", "availability IN ('available', 'unavailable', 'unknown')"));
        products.Property(product => product.Id).HasColumnName("id");
        products.Property(product => product.Provider).HasColumnName("provider").HasMaxLength(16);
        products.Property(product => product.ExternalId).HasColumnName("external_id").HasMaxLength(80);
        products.Property(product => product.Title).HasColumnName("title").HasMaxLength(200);
        products.Property(product => product.Brand).HasColumnName("brand").HasMaxLength(100);
        products.Property(product => product.Category).HasColumnName("category").HasMaxLength(80);
        products.Property(product => product.Description).HasColumnName("description").HasMaxLength(1000);
        products.Property(product => product.AttributesJson).HasColumnName("attributes_json").HasColumnType("jsonb");
        products.Property(product => product.Availability).HasColumnName("availability").HasMaxLength(16);
        products.Property(product => product.IsDemo).HasColumnName("is_demo");
        products.Property(product => product.UpdatedAt).HasColumnName("updated_at");
        products.HasIndex(product => new { product.Provider, product.ExternalId }).IsUnique();

        var prices = modelBuilder.Entity<PriceObservation>();
        prices.ToTable("price_observations", table => table.HasCheckConstraint(
            "ck_price_observations_price_chf", "price_chf >= 0 AND price_chf <= 21474836.47"));
        prices.Property(price => price.Id).HasColumnName("id");
        prices.Property(price => price.ProductId).HasColumnName("product_id");
        prices.Property(price => price.PriceChf).HasColumnName("price_chf").HasPrecision(12, 2);
        prices.Property(price => price.ObservedAt).HasColumnName("observed_at");
        prices.Property(price => price.Source).HasColumnName("source").HasMaxLength(16);
        prices.Property(price => price.IsDemo).HasColumnName("is_demo");
        prices.HasOne<Product>().WithMany(product => product.Prices).HasForeignKey(price => price.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        prices.HasIndex(price => new { price.ProductId, price.ObservedAt, price.Source }).IsUnique();
        prices.HasIndex(price => new { price.ProductId, price.ObservedAt }).IsDescending(false, true);
    }
}

public sealed class Product
{
    public required Guid Id { get; init; }
    public required string Provider { get; init; }
    public required string ExternalId { get; init; }
    public required string Title { get; init; }
    public string? Brand { get; init; }
    public required string Category { get; init; }
    public required string Description { get; init; }
    public required string AttributesJson { get; init; }
    public required string Availability { get; init; }
    public required bool IsDemo { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
    public List<PriceObservation> Prices { get; } = [];
}

public sealed class PriceObservation
{
    public required Guid Id { get; init; }
    public required Guid ProductId { get; init; }
    public required decimal PriceChf { get; init; }
    public required DateTimeOffset ObservedAt { get; init; }
    public required string Source { get; init; }
    public required bool IsDemo { get; init; }
}
