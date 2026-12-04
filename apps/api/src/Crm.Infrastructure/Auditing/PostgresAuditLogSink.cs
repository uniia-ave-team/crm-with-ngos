using System.Collections.Concurrent;
using Crm.Domain.Entities;
using Crm.Infrastructure.DependencyInjection;
using Crm.Infrastructure.Entities;
using Crm.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Infrastructure.Auditing;

/// <summary>
/// Stage 1 PostgreSQL implementation of <see cref="IAuditLogSink"/> storing batches of
/// <see cref="EntityAuditRecord"/> documents into the standalone <c>AuditLogs</c> JSONB table.
/// Replace this single registration in <see cref="AuditingServiceCollectionExtensions"/> to switch
/// to a NoSQL store (MongoDB, OpenSearch, ClickHouse, DynamoDB) without touching any other code.
/// </summary>
/// <param name="scopeFactory">The DI scope factory used to create an isolated <see cref="ApplicationDbContext"/> per batch.</param>
/// <param name="timeProvider">The time provider used to timestamp GDPR user purge watermarks.</param>
public sealed class PostgresAuditLogSink(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider) : IAuditLogSink
{
    private static readonly TimeSpan PurgeWatermarkRetention = TimeSpan.FromMinutes(5);
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _purgedUserWatermarks = new();

    /// <summary>
    /// Records a GDPR purge watermark for <paramref name="userId"/> so any already-buffered in-flight
    /// audit records emitted prior to deletion are dropped (for user PII) or anonymized (for actor references)
    /// before being flushed to PostgreSQL.
    /// </summary>
    /// <param name="userId">The unique identifier of the hard-deleted user.</param>
    public void RegisterUserPurge(Guid userId)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();
        _purgedUserWatermarks[userId] = now;
        PruneExpiredWatermarks(now);
    }

    /// <inheritdoc />
    public async Task WriteBatchAsync(
        IReadOnlyCollection<EntityAuditRecord> batch,
        CancellationToken cancellationToken = default)
    {
        if (batch.Count == 0)
        {
            return;
        }

        var entries = new List<AuditLogEntry>(batch.Count);
        foreach (var record in batch)
        {
            if (IsPurgedUserPiiRecord(record))
            {
                continue;
            }

            EntityAuditRecord sanitized = ShouldAnonymizeActor(record)
                ? record with { ActorUserId = null }
                : record;

            entries.Add(sanitized.ToAuditLogEntry());
        }

        if (entries.Count == 0)
        {
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.ChangeTracker.AutoDetectChangesEnabled = false;

        await dbContext.Set<AuditLogEntry>().AddRangeAsync(entries, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private bool IsPurgedUserPiiRecord(EntityAuditRecord record)
        => !_purgedUserWatermarks.IsEmpty
            && (string.Equals(record.EntityType, nameof(User), StringComparison.Ordinal)
                || string.Equals(record.EntityType, nameof(AuthUser), StringComparison.Ordinal))
            && Guid.TryParse(record.EntityKey, out Guid entityUserId)
            && _purgedUserWatermarks.TryGetValue(entityUserId, out DateTimeOffset purgedAt)
            && record.OccurredAtUtc <= purgedAt;

    private bool ShouldAnonymizeActor(EntityAuditRecord record)
        => record.ActorUserId is { } actorId
            && !_purgedUserWatermarks.IsEmpty
            && _purgedUserWatermarks.TryGetValue(actorId, out DateTimeOffset purgedAt)
            && record.OccurredAtUtc <= purgedAt;

    private void PruneExpiredWatermarks(DateTimeOffset now)
    {
        DateTimeOffset cutoff = now - PurgeWatermarkRetention;
        foreach (var (userId, purgedAt) in _purgedUserWatermarks)
        {
            if (purgedAt < cutoff)
            {
                _purgedUserWatermarks.TryRemove(userId, out _);
            }
        }
    }
}
