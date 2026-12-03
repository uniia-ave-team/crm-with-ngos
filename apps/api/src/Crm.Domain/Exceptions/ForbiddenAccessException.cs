using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Represents a client-facing authorization failure (HTTP 403 Forbidden) backed by a localizable resource code.
/// </summary>
/// <param name="localizedMessage">The localizable resource code and format arguments.</param>
public sealed class ForbiddenAccessException(LocalizedMessage localizedMessage)
    : UnauthorizedAccessException(ErrorMessageResolver.FormatDefault(localizedMessage)), ILocalizableError
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ForbiddenAccessException"/> class from a resource code and arguments.
    /// </summary>
    /// <param name="errorCode">The sequential resource key in <c>Messages.resx</c>.</param>
    /// <param name="args">Optional format arguments.</param>
    public ForbiddenAccessException(string errorCode, params object?[] args)
        : this(LocalizedMessage.Create(errorCode, args))
    {
    }

    /// <inheritdoc />
    public LocalizedMessage LocalizedMessage { get; } = localizedMessage;
}
