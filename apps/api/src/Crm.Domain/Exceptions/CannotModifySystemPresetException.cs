using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Exception thrown when an attempt is made to modify or delete a system preset entity.
/// </summary>
/// <param name="templateId">The unique identifier of the system preset table template.</param>
public sealed class CannotModifySystemPresetException(Guid templateId)
    : DomainValidationException(ErrorCodes.CannotModifySystemPreset, templateId);
