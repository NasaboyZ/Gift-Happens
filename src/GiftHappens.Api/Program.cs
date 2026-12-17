using GiftHappens.Api.Features.Catalog;
using GiftHappens.Api.Infrastructure.Catalog;
using GiftHappens.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks().AddCheck<CatalogHealthCheck>("catalog", tags: ["ready"]);
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    context.ProblemDetails.Extensions["code"] = context.ProblemDetails.Status switch
    {
        400 => "invalid_request",
        404 => "not_found",
        503 => "catalog_unavailable",
        _ => "request_failed",
    };
});
builder.Services.AddDbContext<GiftDbContext>(options =>
    GiftDbContext.Configure(options, builder.Configuration.GetConnectionString("Catalog")));
builder.Services.AddScoped<ICatalogProvider, DemoCatalogProvider>();

var app = builder.Build();
if (!string.Equals(app.Configuration["Catalog:Mode"] ?? "Demo", "Demo", StringComparison.OrdinalIgnoreCase) ||
    app.Configuration.GetValue<bool>("Catalog:Galaxus:Enabled"))
    throw new InvalidOperationException("Live catalogue access requires an approved Galaxus adapter.");

if (app.Configuration.GetValue<bool>("Catalog:InitializeOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<GiftDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = error => error is NpgsqlException or TimeoutException ? 503 : 500,
});
app.UseStatusCodePages();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.MapOpenApi();
app.MapProducts();

app.Run();

public partial class Program { }
