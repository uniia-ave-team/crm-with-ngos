namespace Crm.Application.Interfaces;

/// <summary>
/// Tracks pending <see cref="IRevokedUsersCache"/> mutations within the scope of a single transactional CQRS command.
/// Defers cache writes until after the database transaction commits successfully, and discards pending mutations
/// if the transaction rolls back so rolled-back commands never revoke users and mid-transaction refreshes
/// cannot mint stale role tokens with post-cutoff issuance timestamps.
/// </summary>
public interface IRevokedUsersTransactionTracker
{
    /// <summary>
    /// Registers a full user revocation (<see cref="IRevokedUsersCache.RevokeUserAsync"/>) to execute after commit.
    /// </summary>
    /// <param name="userId">The unique identifier of the user to revoke.</param>
    void RegisterUserRevocation(Guid userId);

    /// <summary>
    /// Registers a selective pre-cutoff token revocation (<see cref="IRevokedUsersCache.RevokeTokensIssuedBeforeAsync"/>)
    /// to execute after commit.
    /// </summary>
    /// <param name="userId">The unique identifier of the user whose prior access tokens should be invalidated.</param>
    void RegisterTokensRevokedBefore(Guid userId);

    /// <summary>
    /// Registers a user unrevocation (<see cref="IRevokedUsersCache.UnrevokeUserAsync"/>) to execute after commit.
    /// </summary>
    /// <param name="userId">The unique identifier of the user to restore.</param>
    void RegisterUserUnrevocation(Guid userId);

    /// <summary>
    /// Executes all pending cache mutations in registration order.
    /// Must be invoked by the transactional pipeline only after the database transaction commits.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous flush operation.</returns>
    Task CommitPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Discards all pending cache mutations without touching <see cref="IRevokedUsersCache"/>.
    /// Must be invoked when the database transaction rolls back.
    /// </summary>
    void DiscardPending();
}
