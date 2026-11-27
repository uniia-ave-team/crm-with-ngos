using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Exception thrown when an attempt is made to assign an inactive or ineligible user as a project member.
/// </summary>
/// <param name="userId">The unique identifier of the user who cannot be assigned.</param>
/// <param name="reason">The localizable reason why the user cannot be assigned to the project.</param>
public sealed class CannotAssignUserToProjectException(Guid userId, LocalizedMessage reason)
    : DomainValidationException(ErrorCodes.CannotAssignUserToProject, userId, reason);
