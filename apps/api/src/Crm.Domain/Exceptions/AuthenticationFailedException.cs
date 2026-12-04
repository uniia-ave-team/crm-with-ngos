using System.Security.Authentication;
using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Represents a client-facing authentication or credential failure (HTTP 401 Unauthorized) backed by a localizable resource code.
/// </summary>
/// <param name="localizedMessage">The localizable resource code and format arguments.</param>
public sealed class AuthenticationFailedException(LocalizedMessage localizedMessage)
    : InvalidCredentialException(ErrorMessageResolver.FormatDefault(localizedMessage)), ILocalizableError
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AuthenticationFailedException"/> class from a resource code and arguments.
    /// </summary>
    /// <param name="errorCode">The sequential resource key in <c>Messages.resx</c>.</param>
    /// <param name="args">Optional format arguments.</param>
    public AuthenticationFailedException(string errorCode, params object?[] args)
        : this(LocalizedMessage.Create(errorCode, args))
    {
    }

    /// <inheritdoc />
    public LocalizedMessage LocalizedMessage { get; } = localizedMessage;
}
