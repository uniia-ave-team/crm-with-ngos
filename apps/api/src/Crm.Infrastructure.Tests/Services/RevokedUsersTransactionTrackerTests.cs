using Crm.Application.Interfaces;
using Crm.Infrastructure.Services.Caching;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Crm.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for <see cref="RevokedUsersTransactionTracker"/> verifying deferred post-commit cache writes
/// and rollback discard behavior.
/// </summary>
public class RevokedUsersTransactionTrackerTests
{
    [Fact]
    public async Task CommitPendingAsyncShouldExecuteQueuedMutationsInOrderOnlyOnCommit()
    {
        var cache = Substitute.For<IRevokedUsersCache>();
        var tracker = new RevokedUsersTransactionTracker(cache, NullLogger<RevokedUsersTransactionTracker>.Instance);

        var user1 = Guid.CreateVersion7();
        var user2 = Guid.CreateVersion7();
        var user3 = Guid.CreateVersion7();

        tracker.RegisterTokensRevokedBefore(user1);
        tracker.RegisterUserRevocation(user2);
        tracker.RegisterUserUnrevocation(user3);

        await cache.DidNotReceiveWithAnyArgs().RevokeTokensIssuedBeforeAsync(default, CancellationToken.None);
        await cache.DidNotReceiveWithAnyArgs().RevokeUserAsync(default, CancellationToken.None);
        await cache.DidNotReceiveWithAnyArgs().UnrevokeUserAsync(default, CancellationToken.None);

        await tracker.CommitPendingAsync(CancellationToken.None);

        Received.InOrder(() =>
        {
            cache.RevokeTokensIssuedBeforeAsync(user1, CancellationToken.None);
            cache.RevokeUserAsync(user2, CancellationToken.None);
            cache.UnrevokeUserAsync(user3, CancellationToken.None);
        });
    }

    [Fact]
    public async Task DiscardPendingShouldDropMutationsWithoutTouchingCache()
    {
        var cache = Substitute.For<IRevokedUsersCache>();
        var tracker = new RevokedUsersTransactionTracker(cache, NullLogger<RevokedUsersTransactionTracker>.Instance);

        tracker.RegisterUserRevocation(Guid.CreateVersion7());
        tracker.RegisterTokensRevokedBefore(Guid.CreateVersion7());

        tracker.DiscardPending();
        await tracker.CommitPendingAsync(CancellationToken.None);

        await cache.DidNotReceiveWithAnyArgs().RevokeUserAsync(default, CancellationToken.None);
        await cache.DidNotReceiveWithAnyArgs().RevokeTokensIssuedBeforeAsync(default, CancellationToken.None);
    }
}
