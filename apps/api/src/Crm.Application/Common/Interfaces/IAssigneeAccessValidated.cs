using Crm.Application.Enums;

namespace Crm.Application.Common.Interfaces;

/// <summary>
/// Marker interface implemented by commands that assign target users to a project or task,
/// enabling <see cref="Behaviors.AssigneeAccessValidationBehavior{TRequest, TResponse}"/> to verify
/// that active target assignees hold the required global access rights before opening a database transaction.
/// </summary>
public interface IAssigneeAccessValidated
{
    /// <summary>
    /// Gets the collection of target user identifiers being assigned by this command.
    /// </summary>
    IReadOnlyCollection<Guid> TargetAssigneeIds { get; }

    /// <summary>
    /// Gets the target resource kind determining required global access rights and exception type.
    /// </summary>
    AssigneeTargetKind AssigneeTargetKind { get; }
}
