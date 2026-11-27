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
    /// to resolve request culture from the <c>Accept-Language</c> HTTP header across all discovered resource cultures.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddCustomLocalization(this IServiceCollection services)
    {
        CultureInfo defaultCulture = ErrorMessageResolver.GetDefaultCulture();
        IReadOnlyList<CultureInfo> supportedCultures = ErrorMessageResolver.GetAvailableCultures();

        services.AddLocalization();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            options.DefaultRequestCulture = new RequestCulture(defaultCulture);
            options.SupportedCultures = [.. supportedCultures];
            options.SupportedUICultures = [.. supportedCultures];
            options.FallBackToParentCultures = true;
            options.FallBackToParentUICultures = true;
            options.RequestCultureProviders =
            [
                new AcceptLanguageHeaderRequestCultureProvider(),
            ];
        });

        return services;
    }
}
