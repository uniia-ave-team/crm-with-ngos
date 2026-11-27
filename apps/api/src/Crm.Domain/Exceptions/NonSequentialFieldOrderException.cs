using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Exception thrown when field schema definitions contain non-sequential display order values.
/// </summary>
public sealed class NonSequentialFieldOrderException()
    : NonSequentialOrderException(ErrorCodes.NonSequentialFieldOrder);
