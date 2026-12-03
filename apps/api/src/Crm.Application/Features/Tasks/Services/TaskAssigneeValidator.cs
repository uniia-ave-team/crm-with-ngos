using Crm.Application.Interfaces;
using Crm.Domain.Common;
using Crm.Domain.Entities;
using Crm.Domain.Enums;
using Crm.Domain.Exceptions;
using Crm.Domain.Interfaces.Repositories;
using Crm.Domain.Resources;

namespace Crm.Application.Features.Tasks.Services;

/// <summary>
/// Validates task assignee identifiers without loading full user entities.
/// </summary>
/// <param name="userRepository">The user repository for querying user activation statuses.</param>
/// <param name="projectRepository">The project repository for querying project memberships.</param>
/// <param name="authRoleRepository">The role repository for checking global project access on private projects.</param>
/// <param name="permissionService">The permission service used to verify <see cref="AccessRight.ManageAllProjects"/>.</param>
public sealed class TaskAssigneeValidator(
    IUserRepository userRepository,
    IProjectRepository projectRepository,
    IAuthRoleRepository authRoleRepository,
    IPermissionService permissionService) : ITaskAssigneeValidator
{
    /// <inheritdoc />
    public async Task ValidateAsync(
        IReadOnlyCollection<Guid> assigneeIds,
        Guid projectId,
        ProjectAccess projectAccess,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assigneeIds);
        ArgumentNullException.ThrowIfNull(projectAccess);

        List<Guid> distinctIds = [.. assigneeIds.Distinct()];
        if (distinctIds.Count == 0)
        {
            return;
        }

        Dictionary<Guid, bool> activeStatuses = await userRepository.GetActiveStatusesAsync(distinctIds, cancellationToken);
        bool isPrivate = projectAccess.Visibility == ProjectVisibility.Private;
        HashSet<Guid>? memberIds = isPrivate
            ? await projectRepository.GetMemberUserIdsAsync(projectId, distinctIds, cancellationToken)
            : null;

        List<Guid> activeNonMembers = isPrivate && memberIds is not null
            ? [.. distinctIds.Where(id => activeStatuses.TryGetValue(id, out bool isActive) && isActive && !memberIds.Contains(id))]
            : [];

        Dictionary<Guid, List<Guid>>? nonMemberRoles = activeNonMembers.Count > 0
            ? await authRoleRepository.GetRoleIdsByUserIdsAsync(activeNonMembers, cancellationToken)
            : null;

        foreach (Guid userId in distinctIds)
        {
            if (!activeStatuses.TryGetValue(userId, out bool isActive))
            {
                throw new EntityNotFoundException<User>(userId);
            }

            if (!isActive)
            {
                throw new CannotAssignUserToTaskException(userId, new LocalizedMessage(ErrorCodes.UserAccountDeactivated));
            }

            if (isPrivate && memberIds is not null && !memberIds.Contains(userId))
            {
                bool hasGlobalProjectAccess = nonMemberRoles is not null
                    && nonMemberRoles.TryGetValue(userId, out List<Guid>? roleIds)
                    && await permissionService.HasAccessAsync(roleIds, cancellationToken, AccessRight.ManageAllProjects);

                if (!hasGlobalProjectAccess)
                {
                    throw new CannotAssignUserToTaskException(userId, LocalizedMessage.Create(ErrorCodes.NoPrivateProjectAccess, projectId));
                }
            }
        }
    }
}
