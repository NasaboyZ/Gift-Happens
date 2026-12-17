using GiftHappens.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GiftHappens.Api.Tests;

[Collection("PostgreSQL")]
public sealed class CatalogPersistenceTests(PostgresFixture postgres)
{
    [Fact]
    public async Task MigrationSeedsTheDemoCatalogOnceAndEnforcesConstraints()
    {
        var options = new DbContextOptionsBuilder<GiftDbContext>();
        GiftDbContext.Configure(options, postgres.ConnectionString);
        await using var db = new GiftDbContext(options.Options);

        await db.Database.MigrateAsync();
        var initialCount = await db.Products.CountAsync();
        Assert.InRange(initialCount, 16, 24);
        Assert.True(await db.PriceObservations.AnyAsync());

        await db.Database.MigrateAsync();
        Assert.Equal(initialCount, await db.Products.CountAsync());

        var duplicate = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync("""
                INSERT INTO products (id, provider, external_id, title, category, description, attributes_json,
                    availability, is_demo, updated_at)
                SELECT gen_random_uuid(), provider, external_id, title, category, description, attributes_json,
                    availability, is_demo, updated_at FROM products LIMIT 1
                """));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicate.SqlState);

        var negativePrice = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync("""
                INSERT INTO price_observations (id, product_id, price_chf, observed_at, source, is_demo)
                SELECT gen_random_uuid(), id, -1, now(), 'demo', true FROM products LIMIT 1
                """));
        Assert.Equal(PostgresErrorCodes.CheckViolation, negativePrice.SqlState);

        var orphanPrice = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync("""
                INSERT INTO price_observations (id, product_id, price_chf, observed_at, source, is_demo)
                VALUES (gen_random_uuid(), gen_random_uuid(), 5, now(), 'demo', true)
                """));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, orphanPrice.SqlState);
    }
}
