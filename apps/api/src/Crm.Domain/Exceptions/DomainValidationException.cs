using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Represents errors that occur when domain validation fails.
/// </summary>
/// <param name="localizedMessage">The localizable resource code and format arguments.</param>
public class DomainValidationException(LocalizedMessage localizedMessage)
    : Exception(ErrorMessageResolver.FormatDefault(localizedMessage)), ILocalizableError
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DomainValidationException"/> class from a resource code and optional arguments.
    /// </summary>
    /// <param name="errorCode">The sequential resource key in <c>Messages.resx</c> (or fallback message).</param>
    /// <param name="args">Optional format arguments substituted into the localized template.</param>
    public DomainValidationException(string errorCode, params object?[] args)
        : this(LocalizedMessage.Create(errorCode, args))
    {
    }

    /// <inheritdoc />
    public LocalizedMessage LocalizedMessage { get; } = localizedMessage;
}
