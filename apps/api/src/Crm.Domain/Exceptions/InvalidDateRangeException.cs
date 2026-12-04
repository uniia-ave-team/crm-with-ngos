using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Exception thrown when an entity's end date is earlier than its start date.
/// </summary>
public sealed class InvalidDateRangeException()
    : DomainValidationException(ErrorCodes.InvalidDateRange);
