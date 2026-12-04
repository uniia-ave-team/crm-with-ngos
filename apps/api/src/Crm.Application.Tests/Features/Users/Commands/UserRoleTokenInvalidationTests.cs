using Crm.Application.Dtos.Roles;
using Crm.Application.Features.Users.Commands;
using Crm.Application.Interfaces;
using Crm.Domain.Constants;
using Crm.Domain.Exceptions;
using Crm.Domain.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;

namespace Crm.Application.Tests.Features.Users.Commands;

/// <summary>
/// Unit tests verifying that assigning or removing user roles registers deferred post-commit token invalidation
/// via <see cref="IRevokedUsersTransactionTracker.RegisterTokensRevokedBefore"/>.
/// </summary>
public class UserRoleTokenInvalidationTests
{
    private readonly IAuthRoleRepository _roleRepository = Substitute.For<IAuthRoleRepository>();
    private readonly IIdentityService _identityService = Substitute.For<IIdentityService>();
    private readonly IRevokedUsersTransactionTracker _revokedUsersTracker = Substitute.For<IRevokedUsersTransactionTracker>();

    [Fact]
    public async Task AssignUserRoleShouldRegisterDeferredTokenInvalidationAfterRoleAssignment()
    {
        var userId = Guid.CreateVersion7();
        var roleId = Guid.CreateVersion7();

        _roleRepository.GetAsync<RoleUserDto>(roleId, Arg.Any<CancellationToken>())
            .Returns(new RoleUserDto(roleId, "Coordinator"));

        var handler = new AssignUserRoleCommandHandler(
            _roleRepository,
            _identityService,
            _revokedUsersTracker,
            Substitute.For<ILogger<AssignUserRoleCommandHandler>>());

        await handler.Handle(new AssignUserRoleCommand(userId, roleId), TestContext.Current.CancellationToken);

        Received.InOrder(() =>
        {
            _identityService.AddToRoleAsync(userId, "Coordinator", Arg.Any<CancellationToken>());
            _revokedUsersTracker.RegisterTokensRevokedBefore(userId);
        });
    }

    [Fact]
    public async Task RemoveUserRoleShouldRegisterDeferredTokenInvalidationAfterRoleRemoval()
    {
        var userId = Guid.CreateVersion7();
        var roleId = Guid.CreateVersion7();

        _roleRepository.GetAsync<RoleUserDto>(roleId, Arg.Any<CancellationToken>())
            .Returns(new RoleUserDto(roleId, RoleConstants.Admin));
        _roleRepository.IsUserLastAdminAsync(userId, Arg.Any<CancellationToken>()).Returns(false);

        var handler = new RemoveUserRoleCommandHandler(
            _identityService,
            _roleRepository,
            _revokedUsersTracker,
            Substitute.For<ILogger<RemoveUserRoleCommandHandler>>());

        await handler.Handle(new RemoveUserRoleCommand(userId, roleId), TestContext.Current.CancellationToken);

        Received.InOrder(() =>
        {
            _identityService.RemoveFromRoleAsync(userId, RoleConstants.Admin, Arg.Any<CancellationToken>());
            _revokedUsersTracker.RegisterTokensRevokedBefore(userId);
        });
    }

    [Fact]
    public async Task RemoveUserRoleWhenLastAdminShouldThrowWithoutInvalidatingTokens()
    {
        var userId = Guid.CreateVersion7();
        var roleId = Guid.CreateVersion7();

        _roleRepository.GetAsync<RoleUserDto>(roleId, Arg.Any<CancellationToken>())
            .Returns(new RoleUserDto(roleId, RoleConstants.Admin));
        _roleRepository.IsUserLastAdminAsync(userId, Arg.Any<CancellationToken>()).Returns(true);

        var handler = new RemoveUserRoleCommandHandler(
            _identityService,
            _roleRepository,
            _revokedUsersTracker,
            Substitute.For<ILogger<RemoveUserRoleCommandHandler>>());

        await Should.ThrowAsync<DomainValidationException>(async () =>
            await handler.Handle(new RemoveUserRoleCommand(userId, roleId), TestContext.Current.CancellationToken));

        _revokedUsersTracker.DidNotReceiveWithAnyArgs()
            .RegisterTokensRevokedBefore(default);
    }
}
