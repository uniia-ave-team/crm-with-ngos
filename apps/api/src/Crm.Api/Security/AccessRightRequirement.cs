using Crm.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace Crm.Api.Security;

/// <summary>
/// Authorization requirement representing one or more <see cref="AccessRight"/> permissions needed to access an endpoint.
/// </summary>
/// <param name="requiredRights">The required access rights.</param>
public sealed class AccessRightRequirement(params AccessRight[] requiredRights) : IAuthorizationRequirement
{
    /// <summary>
    /// Gets the deduplicated <see cref="AccessRight"/> permissions required by this requirement.
    /// </summary>
    public IReadOnlyList<AccessRight> RequiredRights => RequiredRightsArray;

    internal AccessRight[] RequiredRightsArray { get; } = requiredRights switch
    {
        null or [] => throw new ArgumentException("At least one access right must be specified.", nameof(requiredRights)),
        [var single] => [single],
        _ => [.. requiredRights.Distinct()],
    };
}
