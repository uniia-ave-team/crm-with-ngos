using Crm.Domain.Resources;
using Microsoft.AspNetCore.Identity;

namespace Crm.Infrastructure.Services.Identity;

/// <summary>
/// Represents an <see cref="IdentityError"/> carrying a localizable resource code and format arguments.
/// </summary>
public sealed class LocalizedIdentityError : IdentityError
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizedIdentityError"/> class.
    /// </summary>
    /// <param name="identityCode">The ASP.NET Core Identity error code.</param>
    /// <param name="localizedMessage">The localizable resource code and format arguments.</param>
    public LocalizedIdentityError(string identityCode, LocalizedMessage localizedMessage)
    {
        Code = identityCode;
        LocalizedMessage = localizedMessage;
        Description = ErrorMessageResolver.FormatDefault(localizedMessage);
    }

    /// <summary>
    /// Gets the localizable resource message associated with this Identity error.
    /// </summary>
    public LocalizedMessage LocalizedMessage { get; }
}
