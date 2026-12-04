namespace Crm.Application.Interfaces;

/// <summary>
/// Purges and redacts personal data belonging to a deleted user from entity audit logs
/// as part of GDPR hard-deletion, and suppresses any in-flight audit entries generated
/// by the deletion itself.
/// </summary>
public interface IAuditLogPurgeService
{
    /// <summary>
    /// Permanently removes persisted audit log entries storing PII for <paramref name="userId"/>,
    /// anonymizes <c>ActorUserId</c> references on unrelated audit rows, and suppresses any in-flight
    /// or transaction-buffered audit entries for that user.
    /// </summary>
    /// <param name="userId">The unique identifier of the user being hard-deleted.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous GDPR audit purge operation.</returns>
    Task PurgeUserAuditDataAsync(Guid userId, CancellationToken cancellationToken = default);
}
