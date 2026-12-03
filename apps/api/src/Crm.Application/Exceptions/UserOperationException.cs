using Crm.Application.Enums;
using Crm.Domain.Exceptions;
using Crm.Domain.Resources;

namespace Crm.Application.Exceptions;

/// <summary>
/// Represents an exception that is thrown when a user or role identity management operation fails.
/// </summary>
/// <param name="operation">The identity operation that failed.</param>
/// <param name="errors">The localizable identity error messages produced by the operation.</param>
public sealed class UserOperationException(UserOperation operation, LocalizedMessageList errors)
    : DomainValidationException(ErrorCodes.UserOperationFailed, operation, errors);
