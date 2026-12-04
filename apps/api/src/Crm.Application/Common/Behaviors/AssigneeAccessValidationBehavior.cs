using Crm.Application.Common.Interfaces;
using Crm.Application.Enums;
using Crm.Application.Interfaces;
using Crm.Domain.Enums;
using Crm.Domain.Exceptions;
using Crm.Domain.Interfaces.Repositories;
using Crm.Domain.Resources;
using Mediator;

namespace Crm.Application.Common.Behaviors;

/// <summary>
/// Pipeline behavior that verifies active target assignees on <see cref="IAssigneeAccessValidated"/> commands
/// hold the required global access rights (<see cref="AccessRight.ViewProject"/> for project/task assignments,
/// plus <see cref="AccessRight.ViewTask"/> for task assignments) before opening a database transaction.
/// Missing or deactivated users are left to command handlers/validators to report with canonical 404/deactivated errors.
/// </summary>
/// <typeparam name="TRequest">The assignee-validated command type.</typeparam>
/// <typeparam name="TResponse">The response type returned by the handler.</typeparam>
/// <param name="userRepository">The repository used to check which target assignees exist and are active.</param>
/// <param name="authRoleRepository">The repository used to batch-load role IDs for target assignees.</param>
/// <param name="permissionService">The service used to evaluate global role permissions.</param>
public sealed class AssigneeAccessValidationBehavior<TRequest, TResponse>(
    IUserRepository userRepository,
    IAuthRoleRepository authRoleRepository,
    IPermissionService permissionService) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IAssigneeAccessValidated, IMessage
{
    /// <inheritdoc />
    public async ValueTask<TResponse> Handle(
        TRequest message,
        MessageHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        List<Guid> distinctIds = [.. message.TargetAssigneeIds.Where(id => id != Guid.Empty).Distinct()];
        if (distinctIds.Count == 0)
        {
            return await next(message, cancellationToken);
        }

        Dictionary<Guid, bool> activeStatuses = await userRepository.GetActiveStatusesAsync(distinctIds, cancellationToken);
        List<Guid> activeUserIds = [.. distinctIds.Where(id => activeStatuses.TryGetValue(id, out bool isActive) && isActive)];

        if (activeUserIds.Count == 0)
        {
            return await next(message, cancellationToken);
        }

        Dictionary<Guid, List<Guid>> roleIdsByUser = await authRoleRepository.GetRoleIdsByUserIdsAsync(activeUserIds, cancellationToken);

        foreach (Guid userId in activeUserIds)
        {
            List<Guid> roleIds = roleIdsByUser.TryGetValue(userId, out var roles) ? roles : [];

            bool canViewProjects = await permissionService.HasAccessAsync(roleIds, cancellationToken, AccessRight.ViewProject);
            if (!canViewProjects)
            {
                var reason = new LocalizedMessage(ErrorCodes.UserLacksProjectAccess);
                throw message.AssigneeTargetKind == AssigneeTargetKind.Project
                    ? new CannotAssignUserToProjectException(userId, reason)
                    : new CannotAssignUserToTaskException(userId, reason);
            }

            if (message.AssigneeTargetKind == AssigneeTargetKind.Task
                && !await permissionService.HasAccessAsync(roleIds, cancellationToken, AccessRight.ViewTask))
            {
                throw new CannotAssignUserToTaskException(userId, new LocalizedMessage(ErrorCodes.UserLacksTaskAccess));
            }
        }

        return await next(message, cancellationToken);
    }
}
