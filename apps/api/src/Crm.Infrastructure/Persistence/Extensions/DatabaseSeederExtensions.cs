using Crm.Application.Common.Consts;
using Crm.Application.Interfaces;
using Crm.Infrastructure.Persistence.Seeders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crm.Infrastructure.Persistence.Extensions;

/// <summary>
/// Provides extension methods for application initialization and database seeding.
/// </summary>
public static partial class DatabaseSeederExtensions
{
    /// <summary>
    /// Creates an isolated service scope from the specified service provider to safely resolve
    /// and execute application database seeders asynchronously.
    /// </summary>
    /// <param name="serviceProvider">The application service provider instance used to create a dependency injection scope.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous database seeding operation.</returns>
    /// <exception cref="InvalidOperationException">Thrown if required services (such as <see cref="AdminRoleSeeder"/>) are not registered in the dependency injection container.</exception>
    public static async Task SeedDatabaseAsync(this IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var logger = services.GetService<ILoggerFactory>()
            ?.CreateLogger(typeof(DatabaseSeederExtensions)) ?? NullLogger.Instance;

        LogSeedingDatabase(logger);

        var seeders = services.GetServices<IDatabaseSeeder>();

        foreach (var seeder in seeders)
        {
            await seeder.SeedAsync(cancellationToken);
        }

        var permissionsCache = services.GetRequiredService<IRolePermissionsCache>();
        await permissionsCache.SeedAllRolesCacheAsync(cancellationToken);

        LogDatabaseSeeded(logger);
    }

    [LoggerMessage(EventId = LogEventIds.SeedingDatabase, Level = LogLevel.Information, Message = "Starting database seeding and permission cache initialization.")]
    private static partial void LogSeedingDatabase(ILogger logger);

    [LoggerMessage(EventId = LogEventIds.DatabaseSeeded, Level = LogLevel.Information, Message = "Database seeding and permission cache initialization completed.")]
    private static partial void LogDatabaseSeeded(ILogger logger);
}
