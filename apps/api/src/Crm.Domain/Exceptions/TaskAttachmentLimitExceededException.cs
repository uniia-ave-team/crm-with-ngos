using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Exception thrown when a task reaches its maximum allowed number of file attachments.
/// </summary>
/// <param name="maxAttachments">The maximum permitted number of attachments per task.</param>
public sealed class TaskAttachmentLimitExceededException(int maxAttachments)
    : DomainValidationException(ErrorCodes.TaskAttachmentLimitExceeded, maxAttachments);
