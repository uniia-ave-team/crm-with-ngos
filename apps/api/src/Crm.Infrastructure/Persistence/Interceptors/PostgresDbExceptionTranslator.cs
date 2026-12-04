using Crm.Domain.Enums;
using Crm.Domain.Exceptions;
using Crm.Domain.Resources;
using Crm.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Crm.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Translates PostgreSQL and EF Core persistence exceptions into domain conflict exceptions
/// without leaking database-specific details to upper layers.
/// </summary>
public sealed class PostgresDbExceptionTranslator : IDbExceptionTranslator
{
    internal static readonly string UniqueViolationMessage = ErrorMessageResolver.FormatDefault(ErrorCodes.DatabaseUniqueViolation);
    internal static readonly string ForeignKeyViolationMessage = ErrorMessageResolver.FormatDefault(ErrorCodes.DatabaseForeignKeyViolation);
    internal static readonly string ConcurrencyConflictMessage = ErrorMessageResolver.FormatDefault(ErrorCodes.DatabaseConcurrencyConflict);

    /// <inheritdoc />
    public Exception? Translate(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var visited = new HashSet<Exception>(ReferenceEqualityComparer.Instance);
        var queue = new Queue<Exception>();
        queue.Enqueue(exception);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!visited.Add(current))
            {
                continue;
            }

            if (current is ConflictException existingConflict)
            {
                return existingConflict;
            }

            if (current is DbUpdateConcurrencyException concurrencyException)
            {
                return IsIdentityConcurrencyException(concurrencyException)
                    ? null
                    : new ConcurrencyConflictException(ErrorCodes.DatabaseConcurrencyConflict, exception);
            }

            if (current is PostgresException postgresException)
            {
                var translated = TranslatePostgresException(postgresException, exception);
                if (translated is not null)
                {
                    return translated;
                }
            }

            if (current is AggregateException aggregateException)
            {
                foreach (var inner in aggregateException.InnerExceptions)
                {
                    queue.Enqueue(inner);
                }
            }
            else if (current.InnerException is not null)
            {
                queue.Enqueue(current.InnerException);
            }
        }

        return null;
    }

    private static bool IsIdentityConcurrencyException(DbUpdateConcurrencyException exception)
        => exception.Entries.Count > 0
           && exception.Entries.All(entry => entry.Entity is AuthUser or AuthRole);

    private static ConflictException? TranslatePostgresException(PostgresException postgresException, Exception originalException)
        => postgresException.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => new ConflictException(
                ErrorCodes.DatabaseUniqueViolation,
                ConflictKind.UniqueViolation,
                originalException),
            PostgresErrorCodes.ForeignKeyViolation => new ConflictException(
                ErrorCodes.DatabaseForeignKeyViolation,
                ConflictKind.ReferenceViolation,
                originalException),
            _ => null,
        };
}
