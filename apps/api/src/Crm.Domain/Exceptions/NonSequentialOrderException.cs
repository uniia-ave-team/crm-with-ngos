using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Exception thrown when display order values are not continuous and sequential starting from 0 without gaps.
/// </summary>
/// <param name="errorCode">The resource key explaining the sequential order violation.</param>
public class NonSequentialOrderException(
    string errorCode = ErrorCodes.NonSequentialOrder)
    : DomainValidationException(errorCode);
