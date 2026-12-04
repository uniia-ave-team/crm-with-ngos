using Crm.Application.Common.Consts;
using Crm.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Crm.Infrastructure.Services.Caching;

/// <summary>
/// Scoped implementation of <see cref="IRevokedUsersTransactionTracker"/> that buffers
/// <see cref="IRevokedUsersCache"/> mutations until the enclosing database transaction commits.
/// </summary>
/// <param name="revokedUsersCache">The underlying revoked-users cache updated post-commit.</param>
/// <param name="logger">The logger used to record deferred cache commit and rollback activity.</param>
public sealed partial class RevokedUsersTransactionTracker(
    IRevokedUsersCache revokedUsersCache,
    ILogger<RevokedUsersTransactionTracker> logger) : IRevokedUsersTransactionTracker
{
    private readonly List<(Guid UserId, MutationKind Kind)> _pendingMutations = [];

    private enum MutationKind : byte
    {
        RevokeUser,
        RevokeTokensIssuedBefore,
        UnrevokeUser,
    }

    /// <inheritdoc />
    public void RegisterUserRevocation(Guid userId)
        => _pendingMutations.Add((userId, MutationKind.RevokeUser));

    /// <inheritdoc />
    public void RegisterTokensRevokedBefore(Guid userId)
        => _pendingMutations.Add((userId, MutationKind.RevokeTokensIssuedBefore));

    /// <inheritdoc />
    public void RegisterUserUnrevocation(Guid userId)
        => _pendingMutations.Add((userId, MutationKind.UnrevokeUser));

    /// <inheritdoc />
    public async Task CommitPendingAsync(CancellationToken cancellationToken = default)
    {
        if (_pendingMutations.Count == 0)
        {
            return;
        }

        LogCommittingMutations(logger, _pendingMutations.Count);

        foreach (var (userId, kind) in _pendingMutations)
        {
            try
            {
                Task operation = kind switch
                {
                    MutationKind.RevokeUser => revokedUsersCache.RevokeUserAsync(userId, cancellationToken),
                    MutationKind.RevokeTokensIssuedBefore => revokedUsersCache.RevokeTokensIssuedBeforeAsync(userId, cancellationToken),
                    MutationKind.UnrevokeUser => revokedUsersCache.UnrevokeUserAsync(userId, cancellationToken),
                    _ => throw new InvalidOperationException($"Unsupported revocation mutation kind: {kind}."),
                };

                await operation;
            }
            catch (Exception ex)
            {
                LogFailedToCommitMutation(logger, ex, kind.ToString(), userId);
            }
        }

        _pendingMutations.Clear();
    }

    /// <inheritdoc />
    public void DiscardPending()
    {
        if (_pendingMutations.Count == 0)
        {
            return;
        }

        LogDiscardingMutations(logger, _pendingMutations.Count);
        _pendingMutations.Clear();
    }

    [LoggerMessage(
        EventId = LogEventIds.CommittingRevokedUsersCacheMutations,
        Level = LogLevel.Debug,
        Message = "Committing {Count} deferred revoked-users cache mutation(s) after transaction commit.")]
    private static partial void LogCommittingMutations(ILogger logger, int count);

    [LoggerMessage(
        EventId = LogEventIds.FailedToCommitRevokedUsersCacheMutation,
        Level = LogLevel.Error,
        Message = "Failed to commit deferred revoked-users cache mutation '{MutationKind}' for user ID '{UserId}'.")]
    private static partial void LogFailedToCommitMutation(ILogger logger, Exception ex, string mutationKind, Guid userId);

    [LoggerMessage(
        EventId = LogEventIds.DiscardingRevokedUsersCacheMutations,
        Level = LogLevel.Debug,
        Message = "Discarding {Count} pending revoked-users cache mutation(s) due to transaction rollback.")]
    private static partial void LogDiscardingMutations(ILogger logger, int count);
}
