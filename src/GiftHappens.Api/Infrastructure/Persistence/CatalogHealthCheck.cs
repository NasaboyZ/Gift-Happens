using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GiftHappens.Api.Infrastructure.Persistence;

internal sealed class CatalogHealthCheck(GiftDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct) =>
        await db.Products.AnyAsync(product => product.IsDemo && product.Provider == "demo", ct)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Demo catalogue is empty.");
}
