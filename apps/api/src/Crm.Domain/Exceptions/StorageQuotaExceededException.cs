using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Exception thrown when a file upload exceeds a task attachment quota or the installation-wide file storage quota.
/// </summary>
/// <param name="localizedMessage">The localizable resource code and format arguments.</param>
public sealed class StorageQuotaExceededException(LocalizedMessage localizedMessage)
    : Exception(ErrorMessageResolver.FormatDefault(localizedMessage)), ILocalizableError
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StorageQuotaExceededException"/> class from a resource code and optional arguments.
    /// </summary>
    /// <param name="errorCode">The sequential resource key in <c>Messages.resx</c> (or fallback message).</param>
    /// <param name="args">Optional format arguments substituted into the localized template.</param>
    public StorageQuotaExceededException(string errorCode, params object?[] args)
        : this(LocalizedMessage.Create(errorCode, args))
    {
    }

    /// <inheritdoc />
    public LocalizedMessage LocalizedMessage { get; } = localizedMessage;
}
