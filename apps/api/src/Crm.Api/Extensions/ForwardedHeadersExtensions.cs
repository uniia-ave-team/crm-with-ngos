using System.Globalization;
using Crm.Api.Options;
using Microsoft.AspNetCore.HttpOverrides;
using SystemIpNetwork = System.Net.IPNetwork;

namespace Crm.Api.Extensions;

/// <summary>
/// Provides extension methods for configuring trusted proxy networks for forwarded headers processing.
/// </summary>
public static class ForwardedHeadersExtensions
{
    /// <summary>
    /// Configures <see cref="ForwardedHeadersOptions"/> so that <c>X-Forwarded-For</c> and
    /// <c>X-Forwarded-Proto</c> are accepted only from the CIDR ranges defined in
    /// <c>ForwardedHeaders:KnownNetworks</c> (or loopback and private networks by default),
    /// from as many proxies in a row as <c>ForwardedHeaders:ForwardLimit</c> allows (one by default).
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to configure.</param>
    /// <param name="configuration">The application configuration containing optional <c>ForwardedHeaders</c> settings.</param>
    /// <returns>The original <see cref="IServiceCollection"/> instance for method chaining.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when any configured network is not a valid CIDR network or the forward limit is not a positive whole number.
    /// </exception>
    public static IServiceCollection AddCustomForwardedHeaders(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var networks = ResolveKnownNetworks(configuration);
        var forwardLimit = ResolveForwardLimit(configuration);

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();

            if (networks.Count == 0)
            {
                options.ForwardedHeaders = ForwardedHeaders.None;
                return;
            }

            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = forwardLimit;

            foreach (var network in networks)
            {
                options.KnownIPNetworks.Add(network);
            }
        });

        return services;
    }

    internal static IReadOnlyList<SystemIpNetwork> ResolveKnownNetworks(IConfiguration configuration)
    {
        var knownNetworksSection = configuration.GetSection(
            $"{ForwardedHeadersSettings.Position}:{nameof(ForwardedHeadersSettings.KnownNetworks)}");

        IReadOnlyList<string> rawCidrs = knownNetworksSection.Exists()
            ? knownNetworksSection.Get<string[]>() ?? []
            : ForwardedHeadersSettings.DefaultKnownNetworks;

        var parsedNetworks = new List<SystemIpNetwork>(rawCidrs.Count);

        foreach (var rawCidr in rawCidrs)
        {
            if (string.IsNullOrWhiteSpace(rawCidr) || !SystemIpNetwork.TryParse(rawCidr.Trim(), out var network))
            {
                throw new InvalidOperationException(
                    $"Invalid CIDR network '{rawCidr}' in configuration section '{ForwardedHeadersSettings.Position}:{nameof(ForwardedHeadersSettings.KnownNetworks)}'.");
            }

            parsedNetworks.Add(network);
        }

        return parsedNetworks;
    }

    internal static int ResolveForwardLimit(IConfiguration configuration)
    {
        var key = $"{ForwardedHeadersSettings.Position}:{nameof(ForwardedHeadersSettings.ForwardLimit)}";
        var rawLimit = configuration[key];

        if (string.IsNullOrWhiteSpace(rawLimit))
        {
            return ForwardedHeadersSettings.DefaultForwardLimit;
        }

        var isValid = int.TryParse(rawLimit.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var limit) && limit >= 1;

        return isValid
            ? limit
            : throw new InvalidOperationException(
                $"Invalid forward limit '{rawLimit}' in configuration key '{key}': expected the number of proxies in front of the API, 1 or more.");
    }
}
