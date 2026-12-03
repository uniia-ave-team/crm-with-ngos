using Crm.Domain.Resources;
using Crm.Infrastructure.Services.Identity;
using Microsoft.AspNetCore.Identity;

namespace Crm.Infrastructure.Extensions;

/// <summary>
/// Provides extension methods for <see cref="IdentityResult"/> to convert Identity errors into localizable payloads.
/// </summary>
public static class IdentityResultExtensions
{
    private const string ErrorSeparator = " | ";

    /// <summary>
    /// Converts errors from an <see cref="IdentityResult"/> into a <see cref="LocalizedMessageList"/>
    /// preserving localizable resource codes for <see cref="LocalizedIdentityError"/> instances.
    /// </summary>
    /// <param name="result">The identity result containing the errors.</param>
    /// <returns>A <see cref="LocalizedMessageList"/> representing the identity errors.</returns>
    public static LocalizedMessageList ToLocalizedErrors(this IdentityResult result)
    {
        LocalizedMessage[] items =
        [
            .. result.Errors.Select(e => e is LocalizedIdentityError localized
                ? localized.LocalizedMessage
                : new LocalizedMessage(e.Description)),
        ];

        return new LocalizedMessageList(items, ErrorSeparator);
    }
}
