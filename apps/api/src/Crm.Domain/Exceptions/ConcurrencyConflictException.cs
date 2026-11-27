using Crm.Domain.Enums;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Represents an exception thrown when a database operation fails due to a concurrent modification or deletion.
/// </summary>
/// <param name="errorCode">The sequential resource key in <c>Messages.resx</c> (or fallback message).</param>
/// <param name="innerException">The optional underlying exception that caused this conflict.</param>
public sealed class ConcurrencyConflictException(string errorCode, Exception? innerException = null)
    : ConflictException(errorCode, ConflictKind.Concurrency, innerException);
