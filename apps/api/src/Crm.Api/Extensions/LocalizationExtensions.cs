using System.Globalization;
using Crm.Domain.Resources;
using Microsoft.AspNetCore.Localization;

namespace Crm.Api.Extensions;

/// <summary>
/// Configures HTTP request culture resolution using the standard <c>Accept-Language</c> header.
/// Supported cultures are discovered automatically from compiled satellite resource assemblies
/// of <see cref="Messages"/>, so adding a new <c>Messages.&lt;culture&gt;.resx</c> file works out of the box.
/// </summary>
public static class LocalizationExtensions
{
    /// <summary>
    /// Registers ASP.NET Core localization services and configures <see cref="RequestLocalizationOptions"/>
    /// to resolve only <see cref="CultureInfo.CurrentUICulture"/> from the <c>Accept-Language</c> HTTP header
    /// across all discovered resource cultures while keeping <see cref="CultureInfo.CurrentCulture"/> invariant
    /// for culture-safe formatting, parsing, and logging.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddCustomLocalization(this IServiceCollection services)
    {
        CultureInfo defaultUiCulture = ErrorMessageResolver.GetDefaultCulture();
        IReadOnlyList<CultureInfo> supportedUiCultures = ErrorMessageResolver.GetAvailableCultures();

        services.AddLocalization();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            options.DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture, defaultUiCulture);
            options.SupportedCultures = [CultureInfo.InvariantCulture];
            options.SupportedUICultures = [.. supportedUiCultures];
            options.FallBackToParentCultures = false;
            options.FallBackToParentUICultures = true;
            options.RequestCultureProviders =
            [
                new AcceptLanguageHeaderRequestCultureProvider(),
            ];
        });

        return services;
    }
}
