using Crm.Application.Common.Interfaces;
using Crm.Application.Enums;
using Crm.Domain.Enums;
using Mediator;

namespace Crm.Application.Features.Tasks.Commands;

/// <summary>
/// Represents a command to assign a user to a task.
/// </summary>
/// <param name="ProjectId">The unique identifier of the parent project.</param>
/// <param name="TaskId">The unique identifier of the task.</param>
/// <param name="UserId">The unique identifier of the user to assign to the task.</param>
public record AssignUserToTaskCommand(
    Guid ProjectId,
    Guid TaskId,
    Guid UserId) : ICommand, ITransactionalCommand, ITaskScoped, IAssigneeAccessValidated
{
    /// <inheritdoc />
    Guid? IProjectScoped.ProjectId => ProjectId;

    /// <inheritdoc />
    ProjectClaim IProjectScoped.RequiredProjectClaim => ProjectClaim.Edit;

    /// <inheritdoc />
    IReadOnlyCollection<Guid> IAssigneeAccessValidated.TargetAssigneeIds => [UserId];

    /// <inheritdoc />
    AssigneeTargetKind IAssigneeAccessValidated.AssigneeTargetKind => AssigneeTargetKind.Task;
}
