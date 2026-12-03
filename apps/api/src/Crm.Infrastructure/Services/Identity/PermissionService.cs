using Crm.Application.Interfaces;
using Crm.Domain.Enums;
using Crm.Domain.Extensions;

namespace Crm.Infrastructure.Services.Identity;

/// <summary>
/// Implements <see cref="IPermissionService"/> to evaluate access rights
/// by aggregating permissions from one or more roles using <see cref="IRolePermissionsCache"/>
/// with fast paths avoiding allocations on single-role and single-right checks.
/// </summary>
/// <param name="permissionsCache">The cache service used to retrieve permissions for specific roles.</param>
public sealed class PermissionService(IRolePermissionsCache permissionsCache) : IPermissionService
{
    /// <inheritdoc />
    public Task<bool> HasAccessAsync(
        List<Guid> roleIds,
        CancellationToken cancellationToken = default,
        params AccessRight[] requiredRights)
    {
        ArgumentNullException.ThrowIfNull(requiredRights);

        return (requiredRights.Length, roleIds?.Count ?? 0) switch
        {
            (_, 0) => Task.FromResult(false),
            (0, _) => Task.FromResult(true),
            (_, 1) => HasSingleRoleAccessAsync(roleIds![0], requiredRights, cancellationToken),
            (1, _) => HasSingleRightAcrossRolesAsync(roleIds!, requiredRights[0], cancellationToken),
            _ => HasAllRightsAcrossRolesAsync(roleIds!, requiredRights, cancellationToken),
        };
    }

    private async Task<bool> HasSingleRoleAccessAsync(
        Guid roleId,
        AccessRight[] requiredRights,
        CancellationToken cancellationToken)
    {
        IReadOnlySet<string> permissions = await permissionsCache.GetRolePermissionsAsync(roleId, cancellationToken);

        for (int i = 0; i < requiredRights.Length; i++)
        {
            if (!permissions.Contains(requiredRights[i].ToClaimValue()))
            {
                return false;
            }
        }

        return true;
    }

    private async Task<bool> HasSingleRightAcrossRolesAsync(
        List<Guid> roleIds,
        AccessRight requiredRight,
        CancellationToken cancellationToken)
    {
        string requiredClaim = requiredRight.ToClaimValue();

        for (int i = 0; i < roleIds.Count; i++)
        {
            IReadOnlySet<string> permissions = await permissionsCache.GetRolePermissionsAsync(roleIds[i], cancellationToken);
            if (permissions.Contains(requiredClaim))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<bool> HasAllRightsAcrossRolesAsync(
        List<Guid> roleIds,
        AccessRight[] requiredRights,
        CancellationToken cancellationToken)
    {
        var rolePermissions = new IReadOnlySet<string>[roleIds.Count];
        int fetchedCount = 0;

        for (int r = 0; r < requiredRights.Length; r++)
        {
            string requiredClaim = requiredRights[r].ToClaimValue();
            bool granted = false;

            for (int i = 0; i < roleIds.Count; i++)
            {
                IReadOnlySet<string> permissions;
                if (i < fetchedCount)
                {
                    permissions = rolePermissions[i];
                }
                else
                {
                    permissions = await permissionsCache.GetRolePermissionsAsync(roleIds[i], cancellationToken);
                    rolePermissions[i] = permissions;
                    fetchedCount = i + 1;
                }

                if (permissions.Contains(requiredClaim))
                {
                    granted = true;
                    break;
                }
            }

            if (!granted)
            {
                return false;
            }
        }

        return true;
    }
}
