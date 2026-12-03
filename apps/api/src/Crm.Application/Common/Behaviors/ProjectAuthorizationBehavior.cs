using Crm.Application.Common.Consts;
using Crm.Application.Common.Interfaces;
using Crm.Application.Interfaces;
using Crm.Domain.Common;
using Crm.Domain.Enums;
using Crm.Domain.Exceptions;
using Crm.Domain.Interfaces.Repositories;
using Crm.Domain.Resources;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Crm.Application.Common.Behaviors;

/// <summary>
/// Mediator pipeline behavior that centralizes project-level authorization and optional task-in-project
/// existence checks for all requests implementing <see cref="IProjectScoped"/>.
/// </summary>
/// <typeparam name="TRequest">The type of the project-scoped request being handled.</typeparam>
/// <typeparam name="TResponse">The type of the response returned by the handler.</typeparam>
/// <param name="projectAccessService">The scoped service resolving and caching project access metadata.</param>
/// <param name="taskRepository">The repository for verifying task existence in a project when <see cref="ITaskScoped"/> is implemented.</param>
/// <param name="logger">The logger instance used to record project authorization denials.</param>
public sealed partial class ProjectAuthorizationBehavior<TRequest, TResponse>(
    IProjectAccessService projectAccessService,
    IProjectTaskRepository taskRepository,
    ILogger<ProjectAuthorizationBehavior<TRequest, TResponse>> logger) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IProjectScoped, IMessage
{
    /// <inheritdoc />
    public async ValueTask<TResponse> Handle(
        TRequest message,
        MessageHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        if (message.ProjectId is not { } projectId)
        {
            return await next(message, cancellationToken);
        }

        if (projectId == Guid.Empty)
        {
            throw new DomainValidationException(ErrorCodes.ValidationProjectIdRequired);
        }

        ProjectAccess access = await projectAccessService.GetRequiredAsync(projectId, cancellationToken);
        try
        {
            access.EnsureHasClaim(projectId, message.RequiredProjectClaim);
        }
        catch (UnauthorizedAccessException)
        {
            LogProjectAccessDenied(logger, access.UserId, projectId, message.RequiredProjectClaim);
            throw;
        }

        if (message is ITaskScoped taskScoped)
        {
            if (taskScoped.TaskId == Guid.Empty)
            {
                throw new DomainValidationException(ErrorCodes.ValidationTaskIdRequired);
            }

            await taskRepository.EnsureExistsInProjectAsync(projectId, taskScoped.TaskId, cancellationToken);
        }

        return await next(message, cancellationToken);
    }

    [LoggerMessage(EventId = LogEventIds.ProjectAccessDenied, Level = LogLevel.Warning, Message = "Project access denied for user ID '{UserId}' on project ID '{ProjectId}' lacking required claim '{RequiredClaim}'.")]
    private static partial void LogProjectAccessDenied(ILogger logger, Guid userId, Guid projectId, ProjectClaim requiredClaim);
}
