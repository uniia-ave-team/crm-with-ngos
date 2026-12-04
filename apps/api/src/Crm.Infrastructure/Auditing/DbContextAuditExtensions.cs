using System.Text.Json.Nodes;
using Crm.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Crm.Infrastructure.Auditing;

/// <summary>
/// Provides non-intrusive <see cref="DbContext"/> extension methods for recording audit entries after
/// direct bulk SQL mutations (<c>ExecuteDeleteAsync</c> / <c>ExecuteUpdateAsync</c>) by delegating to the
/// <see cref="EntityAuditSaveChangesInterceptor"/> attached to the context, keeping <see cref="DbContext"/>
/// subclasses completely decoupled from auditing infrastructure.
/// </summary>
internal static class DbContextAuditExtensions
{
    /// <summary>
    /// Enqueues a <see cref="AuditAction.Deleted"/> audit record for a direct bulk SQL deletion
    /// when <typeparamref name="TEntity"/> is decorated with <see cref="Domain.Attributes.AuditableAttribute"/>
    /// and an <see cref="EntityAuditSaveChangesInterceptor"/> is attached to <paramref name="context"/>.
    /// </summary>
    /// <typeparam name="TEntity">The deleted entity type.</typeparam>
    /// <param name="context">The active database context.</param>
    /// <param name="entityKey">The stringified primary key of the deleted entity.</param>
    public static void TryEnqueueBulkDeleteAudit<TEntity>(this DbContext context, string entityKey)
        where TEntity : class
        => ResolveInterceptor(context)?.RecordBulkDelete<TEntity>(context, entityKey);

    /// <summary>
    /// Enqueues an <see cref="AuditAction.Updated"/> audit record for a direct bulk SQL update
    /// when <typeparamref name="TEntity"/> is decorated with <see cref="Domain.Attributes.AuditableAttribute"/>
    /// and an <see cref="EntityAuditSaveChangesInterceptor"/> is attached to <paramref name="context"/>.
    /// </summary>
    /// <typeparam name="TEntity">The updated entity type.</typeparam>
    /// <param name="context">The active database context.</param>
    /// <param name="entityKey">The stringified primary key of the updated entity.</param>
    /// <param name="changes">The property-level before/after diffs applied by the bulk update.</param>
    public static void TryEnqueueBulkUpdateAudit<TEntity>(
        this DbContext context,
        string entityKey,
        IReadOnlyDictionary<string, AuditPropertyChange> changes)
        where TEntity : class
        => ResolveInterceptor(context)?.RecordBulkUpdate<TEntity>(context, entityKey, changes);

    /// <summary>
    /// Enqueues a summarized <see cref="AuditAction.Updated"/> audit record for a bulk JSONB schema synchronization
    /// (<c>crm_sync_jsonb_keys</c>) recording affected row count along with dropped and backfilled field keys.
    /// </summary>
    /// <typeparam name="TEntity">The auditable schema entity type.</typeparam>
    /// <param name="context">The active database context.</param>
    /// <param name="entityKey">The stringified key identifying the synchronized schema.</param>
    /// <param name="propertyPrefix">The property key prefix used in the audit diff (e.g., <c>"RecordsSchemaSync"</c>).</param>
    /// <param name="plan">The schema synchronization plan describing dropped and backfilled keys.</param>
    /// <param name="rowsAffected">The number of rows modified by the bulk SQL update.</param>
    public static void TryEnqueueSchemaSyncAudit<TEntity>(
        this DbContext context,
        string entityKey,
        string propertyPrefix,
        SchemaSyncPlan plan,
        int rowsAffected)
        where TEntity : class
    {
        if (rowsAffected <= 0)
        {
            return;
        }

        var changes = new Dictionary<string, AuditPropertyChange>(StringComparer.Ordinal)
        {
            [$"{propertyPrefix}.AffectedRows"] = new AuditPropertyChange(null, JsonValue.Create(rowsAffected)),
        };

        if (plan.KeysToDrop.Length > 0)
        {
            changes[$"{propertyPrefix}.DroppedKeys"] = new AuditPropertyChange(
                new JsonArray([.. plan.KeysToDrop.Select(k => JsonValue.Create(k))]),
                null);
        }

        if (plan.KeysToBackfill.Length > 0)
        {
            changes[$"{propertyPrefix}.BackfilledKeys"] = new AuditPropertyChange(
                null,
                new JsonArray([.. plan.KeysToBackfill.Select(k => JsonValue.Create(k))]));
        }

        context.TryEnqueueBulkUpdateAudit<TEntity>(entityKey, changes);
    }

    /// <summary>
    /// Suppresses buffered and future audit records for the specified entity key and entity types
    /// in the active transaction when an <see cref="EntityAuditSaveChangesInterceptor"/> is attached,
    /// deferring <paramref name="onCommitted"/> until the transaction commits (or invoking it immediately
    /// when no interceptor or active transaction is present).
    /// </summary>
    /// <param name="context">The active database context.</param>
    /// <param name="entityKey">The stringified primary key to suppress.</param>
    /// <param name="entityNames">The entity type names to suppress.</param>
    /// <param name="onCommitted">Optional callback executed only once the active transaction commits.</param>
    public static void TrySuppressEntityAuditForTransaction(
        this DbContext context,
        string entityKey,
        IReadOnlyCollection<string> entityNames,
        Action? onCommitted = null)
    {
        var interceptor = ResolveInterceptor(context);
        if (interceptor is not null)
        {
            interceptor.SuppressEntityForTransaction(context, entityKey, entityNames, onCommitted);
        }
        else
        {
            onCommitted?.Invoke();
        }
    }

    private static EntityAuditSaveChangesInterceptor? ResolveInterceptor(DbContext context)
        => context.GetService<IDbContextOptions>()
            .FindExtension<CoreOptionsExtension>()
            ?.Interceptors
            ?.OfType<EntityAuditSaveChangesInterceptor>()
            .FirstOrDefault();
}
