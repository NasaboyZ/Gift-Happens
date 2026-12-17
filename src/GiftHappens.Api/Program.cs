using GiftHappens.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddDbContext<GiftDbContext>(options =>
    GiftDbContext.Configure(options, builder.Configuration.GetConnectionString("Catalog")));

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Catalog:InitializeOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<GiftDbContext>().Database.MigrateAsync();
}
app.MapHealthChecks("/health/live");

app.Run();

public partial class Program { }
