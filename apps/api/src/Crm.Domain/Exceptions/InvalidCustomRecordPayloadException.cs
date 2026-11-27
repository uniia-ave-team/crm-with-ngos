namespace Crm.Domain.Exceptions;

/// <summary>
/// Exception thrown when a custom record JSON payload violates the table's field schema or data type rules.
/// </summary>
/// <param name="errorCode">The sequential resource key in <c>Messages.resx</c> (or fallback message).</param>
/// <param name="args">Optional format arguments substituted into the localized template.</param>
public sealed class InvalidCustomRecordPayloadException(string errorCode, params object?[] args)
    : DomainValidationException(errorCode, args);
