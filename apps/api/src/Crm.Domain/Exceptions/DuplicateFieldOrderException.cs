using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Exception thrown when field schema definitions contain duplicate display order values.
/// </summary>
public sealed class DuplicateFieldOrderException()
    : DomainValidationException(ErrorCodes.DuplicateFieldOrder);
