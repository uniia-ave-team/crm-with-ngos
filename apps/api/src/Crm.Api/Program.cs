using System.Reflection;
using Crm.Api.DemoMode;
using Crm.Api.Extensions;
using Crm.Infrastructure.DependencyInjection;
using Crm.Infrastructure.Persistence.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Build-time OpenAPI generation runs this entry point through GetDocument.Insider without a database or secrets.
bool isOpenApiGeneration = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

if (isOpenApiGeneration)
{
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["JwtOptions:Secret"] = "openapi-build-time-placeholder-jwt-secret-0123456789",
        ["JwtOptions:ActionTokenSecret"] = "openapi-build-time-placeholder-action-secret-0123456789",
    });
}

builder.ConfigureServices();

var app = builder.Build();

app.ConfigurePipeline();

if (!isOpenApiGeneration)
{
    const int DatabaseMigrationTimeoutMinutes = 1;
    using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMinutes(DatabaseMigrationTimeoutMinutes));
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(
        app.Lifetime.ApplicationStopping,
        timeoutCts.Token);

    await app.Services.UseInfrastructureDatabaseAsync(cts.Token);
    await app.Services.SeedDatabaseAsync(cts.Token);
    await app.Services.InitializeDemoModeAsync(cts.Token);
}

await app.RunAsync();
