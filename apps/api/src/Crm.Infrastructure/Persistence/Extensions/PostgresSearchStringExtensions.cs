using NpgsqlTypes;

namespace Crm.Infrastructure.Persistence.Extensions;

/// <summary>
/// Provides PostgreSQL-specific string formatting helpers for <c>ILIKE</c> and <c>to_tsquery</c> queries.
/// </summary>
public static class PostgresSearchStringExtensions
{
    /// <summary>
    /// The default escape character used in PostgreSQL <c>ILIKE</c> pattern escaping.
    /// </summary>
    public const string DefaultLikeEscapeChar = "\\";

    private const string DbFunctionExceptionMessage = "This method is for EF Core LINQ queries only.";

    /// <summary>
    /// EF Core database-function stub mapping PostgreSQL's built-in <c>tsvector_to_array(tsvector)</c>.
    /// </summary>
    /// <param name="vector">The PostgreSQL <c>tsvector</c> value.</param>
    /// <returns>The array of lexemes in <paramref name="vector"/> (SQL translation only).</returns>
    public static string[] TsVectorToArray(NpgsqlTsVector vector)
        => throw new NotSupportedException(DbFunctionExceptionMessage);

    /// <summary>
    /// EF Core database-function stub mapping PostgreSQL's built-in <c>array_to_string(text[], text)</c>.
    /// </summary>
    /// <param name="values">The text array to join.</param>
    /// <param name="delimiter">The separator inserted between elements.</param>
    /// <returns>The concatenated string (SQL translation only).</returns>
    public static string ArrayToString(string[] values, string delimiter)
        => throw new NotSupportedException(DbFunctionExceptionMessage);

    /// <summary>
    /// Normalizes a raw user search term before passing it to PostgreSQL <c>to_tsvector</c>,
    /// replacing single quotes and backslashes with spaces so extracted lexemes can be safely quoted inside <c>to_tsquery</c>.
    /// </summary>
    /// <param name="searchTerm">The raw search string provided by the caller.</param>
    /// <returns>A trimmed, sanitized string ready for <c>to_tsvector</c>, or <see langword="null"/> if blank.</returns>
    public static string? SanitizeForTsVector(this string? searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return null;
        }

        string sanitized = searchTerm
            .Replace('\'', ' ')
            .Replace('\\', ' ')
            .Trim();

        return sanitized.Length == 0 ? null : sanitized;
    }

    /// <summary>
    /// Formats a value into an escaped exact-match SQL <c>ILIKE</c> pattern without surrounding wildcards.
    /// </summary>
    /// <param name="term">The input exact match string.</param>
    /// <param name="escapeChar">The escape character used in the SQL <c>ILIKE</c> clause.</param>
    /// <returns>An escaped pattern matching the string case-insensitively without wildcards, or empty string if blank.</returns>
    public static string ToExactLikePattern(this string? term, string escapeChar = DefaultLikeEscapeChar)
    {
        return string.IsNullOrWhiteSpace(term)
            ? string.Empty
            : term.Trim()
                .Replace(escapeChar, $"{escapeChar}{escapeChar}")
                .Replace("%", $"{escapeChar}%")
                .Replace("_", $"{escapeChar}_");
    }

    /// <summary>
    /// Formats a search term into an escaped SQL <c>ILIKE</c> contains wildcard pattern.
    /// </summary>
    /// <param name="term">The input search phrase.</param>
    /// <param name="escapeChar">The escape character used in the SQL <c>ILIKE</c> clause.</param>
    /// <returns>A formatted pattern string with leading and trailing percent signs, or empty string if blank.</returns>
    public static string ToContainsLikePattern(this string? term, string escapeChar = DefaultLikeEscapeChar)
    {
        string escaped = term.ToExactLikePattern(escapeChar);
        return escaped.Length == 0 ? string.Empty : $"%{escaped}%";
    }
}
