using Crm.Application.Common.Behaviors;
using Crm.Application.Common.Security;
using Crm.Application.Dtos.Projects;
using Crm.Application.Dtos.Tasks;
using Crm.Application.Features.Projects.Commands;
using Crm.Application.Features.Projects.Queries;
using Crm.Application.Features.Tasks.Commands;
using Crm.Application.Features.Tasks.Queries;
using Crm.Application.Interfaces;
using Crm.Domain.Common;
using Crm.Domain.Entities;
using Crm.Domain.Enums;
using Crm.Domain.Exceptions;
using Crm.Domain.Interfaces.Repositories;
using Mediator;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;

namespace Crm.Application.Tests.Features.Projects.Behaviors;

/// <summary>
/// Unit tests for <see cref="ProjectAuthorizationBehavior{TRequest, TResponse}"/> verifying centralized
/// project-level authorization, 404 vs 403 semantics, task scoping, and global cross-project queries.
/// </summary>
public class ProjectAuthorizationBehaviorTests
{
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly IProjectTaskRepository _taskRepository = Substitute.For<IProjectTaskRepository>();
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IPermissionService _permissionService = Substitute.For<IPermissionService>();
    private readonly ProjectAccessService _accessService;

    public ProjectAuthorizationBehaviorTests()
    {
        _currentUserService.GetRoleIds().Returns([]);
        _accessService = new ProjectAccessService(_projectRepository, _currentUserService, _permissionService);
    }

    [Fact]
    public async Task PrivateProjectWithoutViewAccessShouldThrowEntityNotFoundException()
    {
        var projectId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _currentUserService.GetUserId().Returns(userId);
        _projectRepository.GetAccessAsync(projectId, userId, Arg.Any<CancellationToken>())
            .Returns(new ProjectAccess(ProjectVisibility.Private, Claim: null, userId));

        var behavior = new ProjectAuthorizationBehavior<GetProjectByIdQuery, ProjectDto>(
            _accessService,
            _taskRepository,
            NullLogger<ProjectAuthorizationBehavior<GetProjectByIdQuery, ProjectDto>>.Instance);

        await Should.ThrowAsync<EntityNotFoundException<Project>>(() =>
            behavior.Handle(
                new GetProjectByIdQuery(projectId) { CurrentUserId = userId },
                (_, _) => ValueTask.FromResult<ProjectDto>(default!),
                CancellationToken.None).AsTask());
    }

    [Fact]
    public async Task PublicProjectNonMemberShouldFailManageCheckWithUnauthorizedAccessException()
    {
        var projectId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _currentUserService.GetUserId().Returns(userId);
        _projectRepository.GetAccessAsync(projectId, userId, Arg.Any<CancellationToken>())
            .Returns(new ProjectAccess(ProjectVisibility.Public, Claim: null, userId));

        var behavior = new ProjectAuthorizationBehavior<DeleteProjectCommand, Unit>(
            _accessService,
            _taskRepository,
            NullLogger<ProjectAuthorizationBehavior<DeleteProjectCommand, Unit>>.Instance);

        await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            behavior.Handle(
                new DeleteProjectCommand(projectId) { CurrentUserId = userId },
                (_, _) => ValueTask.FromResult(Unit.Value),
                CancellationToken.None).AsTask());
    }

    [Fact]
    public async Task TaskScopedRequestShouldVerifyTaskMembershipAndCacheAccessWithinScope()
    {
        var projectId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var expectedAccess = new ProjectAccess(ProjectVisibility.Public, ProjectClaim.Manage, userId);

        _currentUserService.GetUserId().Returns(userId);
        _projectRepository.GetAccessAsync(projectId, userId, Arg.Any<CancellationToken>())
            .Returns(expectedAccess);

        var behavior = new ProjectAuthorizationBehavior<DeleteTaskCommand, Unit>(
            _accessService,
            _taskRepository,
            NullLogger<ProjectAuthorizationBehavior<DeleteTaskCommand, Unit>>.Instance);

        ProjectAccess? observedInsideHandler = null;
        await behavior.Handle(
            new DeleteTaskCommand(projectId, taskId),
            async (_, ct) =>
            {
                observedInsideHandler = await _accessService.GetRequiredAsync(projectId, ct);
                return Unit.Value;
            },
            CancellationToken.None);

        await _taskRepository.Received(1).EnsureExistsInProjectAsync(projectId, taskId, Arg.Any<CancellationToken>());
        await _projectRepository.Received(1).GetAccessAsync(projectId, userId, Arg.Any<CancellationToken>());
        observedInsideHandler.ShouldBe(expectedAccess);
    }

    [Fact]
    public async Task GlobalTaskQueryWithNullProjectIdShouldBypassPerProjectLookup()
    {
        var behavior = new ProjectAuthorizationBehavior<GetProjectTasksQuery, PagedResult<TaskSummaryDto>>(
            _accessService,
            _taskRepository,
            NullLogger<ProjectAuthorizationBehavior<GetProjectTasksQuery, PagedResult<TaskSummaryDto>>>.Instance);

        bool nextCalled = false;
        await behavior.Handle(
            new GetProjectTasksQuery(Filter: "mine") { ProjectId = null },
            (_, _) =>
            {
                nextCalled = true;
                return ValueTask.FromResult(new PagedResult<TaskSummaryDto>([], 0, 1, 10));
            },
            CancellationToken.None);

        nextCalled.ShouldBeTrue();
        await _projectRepository.DidNotReceive().GetAccessAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EmptyGuidProjectIdShouldFailClosedWithDomainValidationException()
    {
        var behavior = new ProjectAuthorizationBehavior<GetProjectByIdQuery, ProjectDto>(
            _accessService,
            _taskRepository,
            NullLogger<ProjectAuthorizationBehavior<GetProjectByIdQuery, ProjectDto>>.Instance);

        bool nextCalled = false;

        await Should.ThrowAsync<DomainValidationException>(() =>
            behavior.Handle(
                new GetProjectByIdQuery(Guid.Empty) { CurrentUserId = Guid.NewGuid() },
                (_, _) =>
                {
                    nextCalled = true;
                    return ValueTask.FromResult<ProjectDto>(default!);
                },
                CancellationToken.None).AsTask());

        nextCalled.ShouldBeFalse();
        await _projectRepository.DidNotReceive().GetAccessAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ManageAllProjectsPermissionShouldAllowManagingPrivateProjectWithoutMembership()
    {
        var projectId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var adminRoleId = Guid.NewGuid();

        _currentUserService.GetUserId().Returns(userId);
        _currentUserService.GetRoleIds().Returns([adminRoleId]);
        _permissionService.HasAccessAsync(
                Arg.Is<List<Guid>>(r => r.SequenceEqual(new[] { adminRoleId })),
                Arg.Any<CancellationToken>(),
                AccessRight.ManageAllProjects)
            .Returns(true);
        _projectRepository.GetAccessAsync(projectId, userId, Arg.Any<CancellationToken>())
            .Returns(new ProjectAccess(ProjectVisibility.Private, Claim: null, userId));

        var behavior = new ProjectAuthorizationBehavior<DeleteProjectCommand, Unit>(
            _accessService,
            _taskRepository,
            NullLogger<ProjectAuthorizationBehavior<DeleteProjectCommand, Unit>>.Instance);

        bool nextCalled = false;
        await behavior.Handle(
            new DeleteProjectCommand(projectId) { CurrentUserId = userId },
            (_, _) =>
            {
                nextCalled = true;
                return ValueTask.FromResult(Unit.Value);
            },
            CancellationToken.None);

        nextCalled.ShouldBeTrue();
    }
}
