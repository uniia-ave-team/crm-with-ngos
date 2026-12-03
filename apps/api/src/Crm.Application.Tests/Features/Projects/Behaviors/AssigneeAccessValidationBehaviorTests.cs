using Crm.Application.Common.Behaviors;
using Crm.Application.Features.Projects.Commands;
using Crm.Application.Features.Tasks.Commands;
using Crm.Application.Interfaces;
using Crm.Domain.Enums;
using Crm.Domain.Exceptions;
using Crm.Domain.Interfaces.Repositories;
using Crm.Domain.Resources;
using Mediator;
using NSubstitute;
using Shouldly;

namespace Crm.Application.Tests.Features.Projects.Behaviors;

/// <summary>
/// Unit tests for <see cref="AssigneeAccessValidationBehavior{TRequest, TResponse}"/> verifying that
/// active target assignees must hold <see cref="AccessRight.ViewProject"/> (and <see cref="AccessRight.ViewTask"/> for tasks)
/// while missing or deactivated users are deferred to handlers/validators for canonical errors.
/// </summary>
public class AssigneeAccessValidationBehaviorTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IAuthRoleRepository _authRoleRepository = Substitute.For<IAuthRoleRepository>();
    private readonly IPermissionService _permissionService = Substitute.For<IPermissionService>();

    [Fact]
    public async Task ProjectMemberAssignmentShouldRejectActiveUserWithoutViewProjectRight()
    {
        var userId = Guid.CreateVersion7();
        var roleId = Guid.CreateVersion7();

        _userRepository.GetActiveStatusesAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, bool> { [userId] = true });
        _authRoleRepository.GetRoleIdsByUserIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, List<Guid>> { [userId] = [roleId] });
        _permissionService.HasAccessAsync(Arg.Any<List<Guid>>(), Arg.Any<CancellationToken>(), AccessRight.ViewProject)
            .Returns(false);

        var behavior = new AssigneeAccessValidationBehavior<AssignProjectMemberCommand, Unit>(
            _userRepository,
            _authRoleRepository,
            _permissionService);

        var ex = await Should.ThrowAsync<CannotAssignUserToProjectException>(() =>
            behavior.Handle(
                new AssignProjectMemberCommand(userId, "Member", ProjectClaim.View) { ProjectId = Guid.CreateVersion7() },
                (_, _) => ValueTask.FromResult(Unit.Value),
                CancellationToken.None).AsTask());

        ex.LocalizedMessage.Code.ShouldBe(ErrorCodes.CannotAssignUserToProject);
    }

    [Fact]
    public async Task TaskAssignmentShouldRejectActiveUserMissingViewTaskRightAndAllowUserWithBothRights()
    {
        var userId = Guid.CreateVersion7();
        var roleId = Guid.CreateVersion7();

        _userRepository.GetActiveStatusesAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, bool> { [userId] = true });
        _authRoleRepository.GetRoleIdsByUserIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, List<Guid>> { [userId] = [roleId] });
        _permissionService.HasAccessAsync(Arg.Any<List<Guid>>(), Arg.Any<CancellationToken>(), AccessRight.ViewProject)
            .Returns(true);
        _permissionService.HasAccessAsync(Arg.Any<List<Guid>>(), Arg.Any<CancellationToken>(), AccessRight.ViewTask)
            .Returns(false);

        var behavior = new AssigneeAccessValidationBehavior<AssignUserToTaskCommand, Unit>(
            _userRepository,
            _authRoleRepository,
            _permissionService);

        var ex = await Should.ThrowAsync<CannotAssignUserToTaskException>(() =>
            behavior.Handle(
                new AssignUserToTaskCommand(Guid.CreateVersion7(), Guid.CreateVersion7(), userId),
                (_, _) => ValueTask.FromResult(Unit.Value),
                CancellationToken.None).AsTask());

        ex.LocalizedMessage.Code.ShouldBe(ErrorCodes.CannotAssignUserToTask);

        _permissionService.HasAccessAsync(Arg.Any<List<Guid>>(), Arg.Any<CancellationToken>(), AccessRight.ViewTask)
            .Returns(true);

        bool nextCalled = false;
        await behavior.Handle(
            new AssignUserToTaskCommand(Guid.CreateVersion7(), Guid.CreateVersion7(), userId),
            (_, _) =>
            {
                nextCalled = true;
                return ValueTask.FromResult(Unit.Value);
            },
            CancellationToken.None);

        nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task MissingOrDeactivatedTargetUserShouldPassThroughToHandlerForCanonicalError()
    {
        var inactiveUserId = Guid.CreateVersion7();
        _userRepository.GetActiveStatusesAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, bool> { [inactiveUserId] = false });

        var behavior = new AssigneeAccessValidationBehavior<AssignProjectMemberCommand, Unit>(
            _userRepository,
            _authRoleRepository,
            _permissionService);

        bool nextCalled = false;
        await behavior.Handle(
            new AssignProjectMemberCommand(inactiveUserId, "Member", ProjectClaim.View) { ProjectId = Guid.CreateVersion7() },
            (_, _) =>
            {
                nextCalled = true;
                return ValueTask.FromResult(Unit.Value);
            },
            CancellationToken.None);

        nextCalled.ShouldBeTrue();
        await _authRoleRepository.DidNotReceiveWithAnyArgs().GetRoleIdsByUserIdsAsync(default!, CancellationToken.None);
    }
}
