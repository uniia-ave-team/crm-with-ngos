using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Represents a base exception thrown when an entity is not found in the data store.
/// </summary>
/// <param name="localizedMessage">The localizable resource code and format arguments.</param>
public abstract class NotFoundException(LocalizedMessage localizedMessage)
    : Exception(ErrorMessageResolver.FormatDefault(localizedMessage)), ILocalizableError
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotFoundException"/> class from a resource code and optional arguments.
    /// </summary>
    /// <param name="errorCode">The sequential resource key in <c>Messages.resx</c> (or fallback message).</param>
    /// <param name="args">Optional format arguments substituted into the localized template.</param>
    protected NotFoundException(string errorCode, params object?[] args)
        : this(LocalizedMessage.Create(errorCode, args))
    {
    }

    /// <inheritdoc />
    public LocalizedMessage LocalizedMessage { get; } = localizedMessage;
}
