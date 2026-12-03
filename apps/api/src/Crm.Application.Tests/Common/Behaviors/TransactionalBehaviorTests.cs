using Crm.Application.Common.Behaviors;
using Crm.Application.Common.Interfaces;
using Crm.Application.Interfaces;
using Mediator;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;

namespace Crm.Application.Tests.Common.Behaviors;

/// <summary>
/// Unit tests for <see cref="TransactionalBehavior{TRequest, TResponse}"/> verifying normal commits,
/// exception rollbacks, and full transactional coverage of all application commands.
/// </summary>
public class TransactionalBehaviorTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IFileTransactionTracker _fileTracker = Substitute.For<IFileTransactionTracker>();
    private readonly IRevokedUsersTransactionTracker _revokedUsersTracker = Substitute.For<IRevokedUsersTransactionTracker>();

    [Fact]
    public async Task HandleWhenHandlerSucceedsShouldCommitTransactionAndDeferredSideEffectsInOrder()
    {
        var ct = TestContext.Current.CancellationToken;
        var expectedId = Guid.NewGuid();

        var behavior = new TransactionalBehavior<RegularCommand, Guid>(
            _unitOfWork,
            _fileTracker,
            _revokedUsersTracker,
            Substitute.For<ILogger<TransactionalBehavior<RegularCommand, Guid>>>());

        var result = await behavior.Handle(
            new RegularCommand(),
            (_, _) => ValueTask.FromResult(expectedId),
            ct);

        result.ShouldBe(expectedId);
        Received.InOrder(() =>
        {
            _unitOfWork.BeginTransactionAsync(ct);
            _unitOfWork.CommitTransactionAsync(ct);
            _revokedUsersTracker.CommitPendingAsync(CancellationToken.None);
            _fileTracker.CommitPendingDeletionsAsync(CancellationToken.None);
        });
        await _unitOfWork.DidNotReceive().RollbackTransactionAsync(Arg.Any<CancellationToken>());
        await _fileTracker.DidNotReceive().RollbackCreatedFilesAsync(Arg.Any<CancellationToken>());
        _revokedUsersTracker.DidNotReceive().DiscardPending();
    }

    [Fact]
    public async Task HandleWhenHandlerThrowsShouldRollbackAndDiscardPendingCacheMutations()
    {
        var ct = TestContext.Current.CancellationToken;

        var behavior = new TransactionalBehavior<RegularCommand, Guid>(
            _unitOfWork,
            _fileTracker,
            _revokedUsersTracker,
            Substitute.For<ILogger<TransactionalBehavior<RegularCommand, Guid>>>());

        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await behavior.Handle(
                new RegularCommand(),
                (_, _) => ValueTask.FromException<Guid>(new InvalidOperationException("boom")),
                ct));

        await _unitOfWork.Received(1).RollbackTransactionAsync(CancellationToken.None);
        _revokedUsersTracker.Received(1).DiscardPending();
        await _fileTracker.Received(1).RollbackCreatedFilesAsync(CancellationToken.None);
        await _unitOfWork.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
        await _revokedUsersTracker.DidNotReceive().CommitPendingAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public void AllApplicationCommandsShouldImplementITransactionalCommand()
    {
        var commandTypes = typeof(ITransactionalCommand).Assembly
            .GetTypes()
            .Where(t =>
                t is { IsClass: true, IsAbstract: false } &&
                t.Name.EndsWith("Command", StringComparison.Ordinal) &&
                typeof(IMessage).IsAssignableFrom(t))
            .ToList();

        commandTypes.ShouldNotBeEmpty();

        foreach (var commandType in commandTypes)
        {
            typeof(ITransactionalCommand).IsAssignableFrom(commandType)
                .ShouldBeTrue($"{commandType.FullName} must implement {nameof(ITransactionalCommand)}.");
        }
    }

    public sealed record RegularCommand : ICommand<Guid>, ITransactionalCommand;
}
