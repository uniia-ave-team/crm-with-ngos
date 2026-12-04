using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Implemented by client-facing domain and application exceptions carrying a resource key and format arguments
/// so server logs always record English text while the HTTP layer renders the message in the caller's request culture.
/// </summary>
public interface ILocalizableError
{
    /// <summary>
    /// Gets the culture-independent resource code and format arguments for this error.
    /// </summary>
    LocalizedMessage LocalizedMessage { get; }
}
