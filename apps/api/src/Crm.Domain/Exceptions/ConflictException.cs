using Crm.Domain.Enums;
using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Represents an exception thrown when an operation conflicts with the current state of a resource.
/// </summary>
/// <param name="localizedMessage">The localizable resource code and format arguments.</param>
/// <param name="kind">The category of the conflict.</param>
/// <param name="innerException">The optional underlying exception that caused this conflict.</param>
public class ConflictException(
    LocalizedMessage localizedMessage,
    ConflictKind kind = ConflictKind.General,
    Exception? innerException = null)
    : Exception(ErrorMessageResolver.FormatDefault(localizedMessage), innerException), ILocalizableError
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConflictException"/> class from a resource code.
    /// </summary>
    /// <param name="errorCode">The sequential resource key in <c>Messages.resx</c> (or fallback message).</param>
    /// <param name="kind">The category of the conflict.</param>
    /// <param name="innerException">The optional underlying exception that caused this conflict.</param>
    public ConflictException(
        string errorCode,
        ConflictKind kind = ConflictKind.General,
        Exception? innerException = null)
        : this(new LocalizedMessage(errorCode), kind, innerException)
    {
    }

    /// <summary>
    /// Gets the category of the conflict.
    /// </summary>
    public ConflictKind Kind { get; } = kind;

    /// <inheritdoc />
    public LocalizedMessage LocalizedMessage { get; } = localizedMessage;
}
