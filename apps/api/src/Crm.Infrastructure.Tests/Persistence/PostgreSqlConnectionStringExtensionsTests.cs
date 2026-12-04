using Crm.Infrastructure.DependencyInjection;
using Crm.Infrastructure.Persistence;
using Crm.Infrastructure.Persistence.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace Crm.Infrastructure.Tests.Persistence;

/// <summary>
/// Verifies that <see cref="PostgreSqlConnectionStringExtensions"/> turns GSS encryption off by default
/// and keeps a mode that the connection string sets explicitly.
/// </summary>
public class PostgreSqlConnectionStringExtensionsTests
{
    private const string BaseConnectionString = "Host=db;Port=5432;Database=crm;Username=crm;Password=crm";

    [Fact]
    public void ConnectionStringWithoutModeShouldDisableGssEncryption()
    {
        var result = new NpgsqlConnectionStringBuilder(
            PostgreSqlConnectionStringExtensions.DisableGssEncryptionByDefault(BaseConnectionString));

        result.GssEncryptionMode.ShouldBe(GssEncryptionMode.Disable);
        result.Host.ShouldBe("db");
        result.Port.ShouldBe(5432);
        result.Database.ShouldBe("crm");
        result.Username.ShouldBe("crm");
        result.Password.ShouldBe("crm");
    }

    [Theory]
    [InlineData("GSS Encryption Mode=Prefer", GssEncryptionMode.Prefer)]
    [InlineData("GSS Encryption Mode=Require", GssEncryptionMode.Require)]
    [InlineData("gss encryption mode=prefer", GssEncryptionMode.Prefer)]
    [InlineData("GssEncryptionMode=Prefer", GssEncryptionMode.Prefer)]
    public void ExplicitModeShouldBeKept(string modeSetting, GssEncryptionMode expectedMode)
    {
        var result = new NpgsqlConnectionStringBuilder(
            PostgreSqlConnectionStringExtensions.DisableGssEncryptionByDefault($"{BaseConnectionString};{modeSetting}"));

        result.GssEncryptionMode.ShouldBe(expectedMode);
    }

    [Fact]
    public void ConfiguredConnectionStringShouldDisableGssEncryption()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PostgreSqlConnection"] = BaseConnectionString,
            })
            .Build();

        var connectionString = configuration.GetPostgreSqlConnectionString();

        connectionString.ShouldNotBeNull();
        new NpgsqlConnectionStringBuilder(connectionString).GssEncryptionMode.ShouldBe(GssEncryptionMode.Disable);
    }

    [Fact]
    public void AddPersistenceShouldConnectWithGssEncryptionDisabled()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PostgreSqlConnection"] = BaseConnectionString,
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPersistence(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        new NpgsqlConnectionStringBuilder(dbContext.Database.GetConnectionString())
            .GssEncryptionMode.ShouldBe(GssEncryptionMode.Disable);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingConnectionStringShouldBeReturnedUnchanged(string? configured)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PostgreSqlConnection"] = configured,
            })
            .Build();

        configuration.GetPostgreSqlConnectionString().ShouldBe(configured);
    }
}
