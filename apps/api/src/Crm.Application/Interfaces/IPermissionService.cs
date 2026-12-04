using Crm.Domain.Enums;

namespace Crm.Application.Interfaces;

/// <summary>
/// Provides centralized logic for evaluating user access rights based on their cached role permissions.
/// </summary>
public interface IPermissionService
{
    /// <summary>
    /// Checks whether the user possesses all specified access rights across their assigned roles.
    /// </summary>
    /// <param name="roleIds">The role identifiers assigned to the user.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="requiredRights">The required access rights (all must be satisfied).</param>
    /// <returns><see langword="true"/> if every required right is granted by at least one role; otherwise, <see langword="false"/>.</returns>
    Task<bool> HasAccessAsync(
        List<Guid> roleIds,
        CancellationToken cancellationToken = default,
        params AccessRight[] requiredRights);
}
