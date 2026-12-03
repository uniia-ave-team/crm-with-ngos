using Crm.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace Crm.Api.Security;

/// <summary>
/// Specifies that the decorated class or method requires the caller to hold
/// all specified <see cref="AccessRight"/> permissions.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class HasAccessRightAttribute : AuthorizeAttribute, IAuthorizationRequirementData
{
    private readonly AccessRightRequirement _requirement;
    private readonly IReadOnlyList<IAuthorizationRequirement> _requirements;

    /// <summary>
    /// Initializes a new instance of the <see cref="HasAccessRightAttribute"/> class
    /// requiring one or more <see cref="AccessRight"/> permissions.
    /// </summary>
    /// <param name="rights">The required access rights (all must be satisfied).</param>
    /// <exception cref="ArgumentException">Thrown when no access rights are specified.</exception>
    public HasAccessRightAttribute(params AccessRight[] rights)
    {
        _requirement = new AccessRightRequirement(rights);
        _requirements =
        [
            new DenyAnonymousAuthorizationRequirement(),
            _requirement,
        ];
    }

    /// <summary>
    /// Gets the deduplicated <see cref="AccessRight"/> permissions required by this attribute.
    /// </summary>
    public IReadOnlyList<AccessRight> Rights => _requirement.RequiredRights;

    /// <inheritdoc />
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => _requirements;
}
