using Crm.Api.DemoMode;
using Crm.Api.DemoMode.Sandbox;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Crm.Api.Tests.DemoMode;

/// <summary>
/// Verifies the connection strings <see cref="PostgresDemoSandboxDatabase"/> builds for sandbox databases.
/// </summary>
public sealed class PostgresDemoSandboxDatabaseTests
{
    private const string BaseConnectionString = "Host=db;Port=5432;Database=crm;Username=crm;Password=crm";
    private const string SandboxId = "0123456789abcdef0123456789abcdef";

    [Fact]
    public void SandboxConnectionsShouldTurnGssEncryptionOffLikeTheSharedOne()
    {
        var database = CreateDatabase(BaseConnectionString);

        var sandbox = new NpgsqlConnectionStringBuilder(database.GetConnectionString(database.GetSandboxDatabaseName(SandboxId)));

        sandbox.Database.ShouldBe("crm_demo_" + SandboxId);
        sandbox.Host.ShouldBe("db");
        sandbox.MaxPoolSize.ShouldBe(new DemoSandboxOptions().MaxPoolSize);
        sandbox.GssEncryptionMode.ShouldBe(GssEncryptionMode.Disable);
    }

    [Fact]
    public void SandboxConnectionsShouldKeepAnExplicitGssEncryptionMode()
    {
        var database = CreateDatabase(BaseConnectionString + ";GSS Encryption Mode=Prefer");

        var sandbox = new NpgsqlConnectionStringBuilder(database.GetConnectionString(database.GetSandboxDatabaseName(SandboxId)));

        sandbox.GssEncryptionMode.ShouldBe(GssEncryptionMode.Prefer);
    }

    private static PostgresDemoSandboxDatabase CreateDatabase(string connectionString) =>
        new(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:PostgreSqlConnection"] = connectionString,
                })
                .Build(),
            MsOptions.Create(new DemoModeOptions()),
            NullLogger<PostgresDemoSandboxDatabase>.Instance);
}
