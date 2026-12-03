using Crm.Application.Interfaces;
using Crm.Domain.Common;
using Crm.Domain.Entities;
using Crm.Domain.Enums;
using Crm.Domain.Exceptions;
using Crm.Domain.Interfaces.Repositories;

namespace Crm.Application.Common.Security;

/// <summary>
/// Scoped resolver that loads and caches <see cref="ProjectAccess"/> metadata per project and user,
/// honoring global <see cref="AccessRight.ManageAllProjects"/> access and avoiding duplicate database queries within a single request.
/// </summary>
/// <param name="projectRepository">The repository for loading project access metadata.</param>
/// <param name="currentUserService">The service for resolving the active user's identifier and role IDs.</param>
/// <param name="permissionService">The service for checking global role permissions.</param>
public sealed class ProjectAccessService(
    IProjectRepository projectRepository,
    ICurrentUserService currentUserService,
    IPermissionService permissionService) : IProjectAccessService
{
    private readonly Dictionary<(Guid ProjectId, Guid UserId), ProjectAccess> _cache = [];
    private (Guid UserId, bool Value)? _globalProjectAccess;

    /// <inheritdoc />
    public async Task<ProjectAccess> GetRequiredAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        Guid userId = currentUserService.GetUserId();
        var key = (projectId, userId);

        if (_cache.TryGetValue(key, out ProjectAccess? cached))
        {
            return cached;
        }

        ProjectAccess access = await projectRepository.GetAccessAsync(projectId, userId, cancellationToken)
            ?? throw new EntityNotFoundException<Project>(projectId);

        bool hasGlobalAccess = await HasGlobalProjectAccessAsync(userId, cancellationToken);
        if (hasGlobalAccess)
        {
            access = access with { HasGlobalProjectAccess = true };
        }

        _cache[key] = access;
        return access;
    }

    private async Task<bool> HasGlobalProjectAccessAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (_globalProjectAccess is { } cached && cached.UserId == userId)
        {
            return cached.Value;
        }

        List<Guid> roleIds = currentUserService.GetRoleIds();
        bool hasGlobalAccess = roleIds.Count > 0
            && await permissionService.HasAccessAsync(roleIds, cancellationToken, AccessRight.ManageAllProjects);
        _globalProjectAccess = (userId, hasGlobalAccess);

        return hasGlobalAccess;
    }
}
