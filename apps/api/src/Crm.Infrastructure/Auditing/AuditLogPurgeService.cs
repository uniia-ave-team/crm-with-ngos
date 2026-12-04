using Crm.Application.Common.Consts;
using Crm.Application.Interfaces;
using Crm.Domain.Entities;
using Crm.Infrastructure.Entities;
using Crm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Crm.Infrastructure.Auditing;

/// <summary>
/// PostgreSQL implementation of <see cref="IAuditLogPurgeService"/> that permanently deletes
/// <see cref="AuditLogEntry"/> rows capturing a deleted user's profile and custom-field PII,
/// anonymizes their <see cref="AuditLogEntry.ActorUserId"/> references on unrelated entities,
/// and suppresses in-flight/transaction-buffered audit records for the deleted user.
/// </summary>
/// <param name="dbContext">The active application database context participating in the delete transaction.</param>
/// <param name="auditLogSink">The audit sink notified post-commit to drop any already-buffered in-flight records for the purged user.</param>
/// <param name="logger">The logger used to record GDPR audit purge outcomes.</param>
public sealed partial class AuditLogPurgeService(
    ApplicationDbContext dbContext,
    PostgresAuditLogSink auditLogSink,
    ILogger<AuditLogPurgeService> logger) : IAuditLogPurgeService
{
    private static readonly string[] UserAuditEntityTypes = [nameof(User), nameof(AuthUser)];

    /// <inheritdoc />
    public async Task PurgeUserAuditDataAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        string userKey = userId.ToString();

        // 1. Suppress any audit entries already buffered in the active transaction (e.g., from User/AuthUser deletion)
        //    and register the sink watermark only once the enclosing transaction commits (discarding it on rollback).
        dbContext.TrySuppressEntityAuditForTransaction(
            userKey,
            UserAuditEntityTypes,
            onCommitted: () => auditLogSink.RegisterUserPurge(userId));

        // 2. Delete persisted audit entries storing User/AuthUser PII and anonymize ActorUserId references.
        int deletedCount;
        int anonymizedCount;

        if (dbContext.Database.IsRelational())
        {
            deletedCount = await dbContext.Set<AuditLogEntry>()
                .Where(e => UserAuditEntityTypes.Contains(e.EntityType) && e.EntityKey == userKey)
                .ExecuteDeleteAsync(cancellationToken);

            anonymizedCount = await dbContext.Set<AuditLogEntry>()
                .Where(e => e.ActorUserId == userId)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(e => e.ActorUserId, (Guid?)null),
                    cancellationToken);
        }
        else
        {
            var piiEntries = await dbContext.Set<AuditLogEntry>()
                .Where(e => UserAuditEntityTypes.Contains(e.EntityType) && e.EntityKey == userKey)
                .ToListAsync(cancellationToken);

            deletedCount = piiEntries.Count;
            if (deletedCount > 0)
            {
                dbContext.Set<AuditLogEntry>().RemoveRange(piiEntries);
            }

            var actorEntries = await dbContext.Set<AuditLogEntry>()
                .Where(e => e.ActorUserId == userId
                    && (!UserAuditEntityTypes.Contains(e.EntityType) || e.EntityKey != userKey))
                .ToListAsync(cancellationToken);

            anonymizedCount = actorEntries.Count;
            foreach (var entry in actorEntries)
            {
                dbContext.Entry(entry).Property(e => e.ActorUserId).CurrentValue = null;
            }

            if (deletedCount > 0 || anonymizedCount > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        LogUserAuditLogsPurged(logger, userId, deletedCount, anonymizedCount);
    }

    [LoggerMessage(
        EventId = LogEventIds.UserAuditLogsPurged,
        Level = LogLevel.Information,
        Message = "Purged {DeletedCount} PII audit log entry(ies) and anonymized {AnonymizedCount} actor reference(s) for deleted user ID '{UserId}'.")]
    private static partial void LogUserAuditLogsPurged(ILogger logger, Guid userId, int deletedCount, int anonymizedCount);
}
