using System.Data.Common;
using Crm.Infrastructure.Consts;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Crm.Infrastructure.Persistence.Extensions;

/// <summary>
/// Provides extension methods for reading the primary PostgreSQL connection string from configuration.
/// </summary>
public static class PostgreSqlConnectionStringExtensions
{
    private const string GssEncryptionModeKeyword = "GSS Encryption Mode";

    /// <summary>
    /// Reads the primary PostgreSQL connection string and turns GSS encryption off
    /// unless the connection string sets <c>GSS Encryption Mode</c> itself.
    /// </summary>
    /// <remarks>
    /// Npgsql tries GSS session encryption on every new physical connection by default (<c>Prefer</c>).
    /// The databases of this API do not use Kerberos, and in the Alpine image concurrent attempts
    /// crashed the process inside the Kerberos libraries (exit code 139).
    /// </remarks>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The connection string, or the configured value unchanged when it is missing or empty.</returns>
    public static string? GetPostgreSqlConnectionString(this IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConfigurationKeys.PostgreSqlConnection);

        return string.IsNullOrWhiteSpace(connectionString)
            ? connectionString
            : DisableGssEncryptionByDefault(connectionString);
    }

    /// <summary>
    /// Adds <c>GSS Encryption Mode=Disable</c> to a connection string that does not specify the mode.
    /// </summary>
    /// <param name="connectionString">The Npgsql connection string.</param>
    /// <returns>The connection string with an explicit GSS encryption mode.</returns>
    internal static string DisableGssEncryptionByDefault(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);

        // The Npgsql builder's ContainsKey is true for every supported keyword. The canonical
        // connection string it produces lists only the keywords that were actually set.
        var setKeywords = new DbConnectionStringBuilder { ConnectionString = builder.ConnectionString };
        if (!setKeywords.ContainsKey(GssEncryptionModeKeyword))
        {
            builder.GssEncryptionMode = GssEncryptionMode.Disable;
        }

        return builder.ConnectionString;
    }
}
