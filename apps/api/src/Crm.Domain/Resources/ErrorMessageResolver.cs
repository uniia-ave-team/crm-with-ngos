using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;

namespace Crm.Domain.Resources;

/// <summary>
/// Resolves localized client-facing messages from <see cref="Messages"/> for either the default neutral
/// resource culture (used in server logs and <see cref="Exception.Message"/>) or the active request UI culture,
/// and discovers available satellite resource cultures automatically from compiled resource assemblies.
/// </summary>
public static partial class ErrorMessageResolver
{
    private static readonly CultureInfo DefaultCulture = ResolveDefaultCulture();

    private static readonly Lazy<IReadOnlyList<CultureInfo>> AvailableCulturesCache = new(
        () =>
        {
            Assembly assembly = typeof(Messages).Assembly;
            string assemblyName = assembly.GetName().Name ?? nameof(Crm);
            string? assemblyDirectory = string.IsNullOrEmpty(assembly.Location)
                ? null
                : Path.GetDirectoryName(assembly.Location);

            bool hasDistinctAssemblyDirectory = assemblyDirectory is not null
                && !string.Equals(assemblyDirectory, AppContext.BaseDirectory, StringComparison.OrdinalIgnoreCase);

            string[] probeDirectories = hasDistinctAssemblyDirectory
                ? [AppContext.BaseDirectory, assemblyDirectory!]
                : [AppContext.BaseDirectory];

            return DiscoverAvailableCultures(DefaultCulture, probeDirectories, assemblyName);
        },
        LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Gets the default neutral culture declared for <see cref="Messages"/> via <see cref="NeutralResourcesLanguageAttribute"/>,
    /// falling back to <see cref="CultureInfo.InvariantCulture"/> when no neutral language attribute is present.
    /// </summary>
    /// <returns>The default <see cref="CultureInfo"/>.</returns>
    public static CultureInfo GetDefaultCulture() => DefaultCulture;

    /// <summary>
    /// Gets all cultures supported by the application: the default neutral culture plus every satellite culture
    /// discovered automatically from compiled <c>*.resources.dll</c> assemblies.
    /// Adding a new <c>Messages.&lt;culture&gt;.resx</c> file makes that culture active automatically without code changes.
    /// </summary>
    /// <returns>A read-only list of supported <see cref="CultureInfo"/> instances.</returns>
    public static IReadOnlyList<CultureInfo> GetAvailableCultures() => AvailableCulturesCache.Value;

    /// <summary>
    /// Formats a resource entry using the invariant neutral resource table (<see cref="CultureInfo.InvariantCulture"/>)
    /// for consistent server logging and default <see cref="Exception.Message"/> values.
    /// </summary>
    /// <param name="code">The sequential resource key in <c>Messages.resx</c>.</param>
    /// <param name="args">Optional format arguments (including nested <see cref="LocalizedMessage"/> values).</param>
    /// <returns>The formatted default message.</returns>
    public static string FormatDefault(string code, params object?[] args)
        => Format(code, args, CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a <see cref="LocalizedMessage"/> using the invariant neutral resource table
    /// for consistent server logging and default <see cref="Exception.Message"/> values.
    /// </summary>
    /// <param name="message">The localized message payload to format.</param>
    /// <returns>The formatted default message.</returns>
    public static string FormatDefault(LocalizedMessage message)
        => Format(message, CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a resource entry using <see cref="CultureInfo.CurrentUICulture"/> for HTTP responses.
    /// </summary>
    /// <param name="code">The sequential resource key in <c>Messages.resx</c>.</param>
    /// <param name="args">Optional format arguments (including nested <see cref="LocalizedMessage"/> values).</param>
    /// <returns>The localized message string for the active UI culture.</returns>
    public static string FormatForCurrentCulture(string code, params object?[] args)
        => Format(code, args, CultureInfo.CurrentUICulture);

    /// <summary>
    /// Formats a <see cref="LocalizedMessage"/> using <see cref="CultureInfo.CurrentUICulture"/> for HTTP responses.
    /// </summary>
    /// <param name="message">The localized message payload to format.</param>
    /// <returns>The localized message string for the active UI culture.</returns>
    public static string FormatForCurrentCulture(LocalizedMessage message)
        => Format(message, CultureInfo.CurrentUICulture);

    /// <summary>
    /// Formats a <see cref="LocalizedMessage"/> using the explicitly provided <paramref name="culture"/>.
    /// </summary>
    /// <param name="message">The localized message payload to format.</param>
    /// <param name="culture">The target culture.</param>
    /// <returns>The formatted message string.</returns>
    public static string Format(LocalizedMessage message, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(message);
        return Format(message.Code, message.Args, culture);
    }

    /// <summary>
    /// Formats a resource key and arguments using the explicitly provided <paramref name="culture"/>,
    /// falling back to the neutral default resource table automatically via <see cref="ResourceManager"/>.
    /// </summary>
    /// <param name="code">The sequential resource key in <c>Messages.resx</c>.</param>
    /// <param name="args">The format arguments substituted into the template.</param>
    /// <param name="culture">The target culture.</param>
    /// <returns>The formatted message string.</returns>
    public static string Format(string code, IReadOnlyList<object?> args, CultureInfo culture)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(culture);

        string template = Messages.ResourceManager.GetString(code, culture) ?? code;

        if (args.Count == 0)
        {
            return template;
        }

        object?[] resolvedArgs = new object?[args.Count];
        for (int i = 0; i < args.Count; i++)
        {
            resolvedArgs[i] = ResolveArg(args[i], culture);
        }

        return string.Format(culture, template, resolvedArgs);
    }

    /// <summary>
    /// Discovers satellite cultures containing <c>{assemblyName}.resources.dll</c> under <paramref name="probeDirectories"/>
    /// and returns a deduplicated list starting with <paramref name="defaultCulture"/>.
    /// </summary>
    /// <param name="defaultCulture">The default neutral culture.</param>
    /// <param name="probeDirectories">Directories to scan for compiled satellite assemblies.</param>
    /// <param name="assemblyName">The base assembly name owning the satellite resource assemblies.</param>
    /// <returns>A deduplicated list of available cultures.</returns>
    internal static IReadOnlyList<CultureInfo> DiscoverAvailableCultures(
        CultureInfo defaultCulture,
        IEnumerable<string> probeDirectories,
        string assemblyName)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var discovered = new List<CultureInfo>();
        string satelliteFileName = $"{assemblyName}.resources.dll";

        if (!string.IsNullOrEmpty(defaultCulture.Name))
        {
            seen.Add(defaultCulture.Name);
        }

        foreach (string directory in probeDirectories)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                continue;
            }

            foreach (string subDirectory in Directory.EnumerateDirectories(directory))
            {
                string cultureName = Path.GetFileName(subDirectory);
                if (string.IsNullOrWhiteSpace(cultureName)
                    || !CultureTagPattern().IsMatch(cultureName)
                    || !File.Exists(Path.Combine(subDirectory, satelliteFileName)))
                {
                    continue;
                }

                try
                {
                    var culture = CultureInfo.GetCultureInfo(cultureName);
                    if (seen.Add(culture.Name))
                    {
                        discovered.Add(culture);
                    }
                }
                catch (CultureNotFoundException)
                {
                    // Ignore subdirectories that do not correspond to a valid culture identifier.
                }
            }
        }

        discovered.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name));

        var result = new List<CultureInfo>(discovered.Count + 1) { defaultCulture };
        result.AddRange(discovered);
        return result;
    }

    private static CultureInfo ResolveDefaultCulture()
    {
        NeutralResourcesLanguageAttribute? attribute = typeof(Messages).Assembly
            .GetCustomAttribute<NeutralResourcesLanguageAttribute>();

        if (attribute is null || string.IsNullOrWhiteSpace(attribute.CultureName))
        {
            return CultureInfo.InvariantCulture;
        }

        try
        {
            return CultureInfo.GetCultureInfo(attribute.CultureName);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private static object? ResolveArg(object? arg, CultureInfo culture) => arg switch
    {
        LocalizedMessage nested => Format(nested, culture),
        LocalizedMessageList list => string.Join(list.Separator, list.Items.Select(item => Format(item, culture))),
        _ => arg,
    };

    [GeneratedRegex(@"^[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8})*$", RegexOptions.CultureInvariant)]
    private static partial Regex CultureTagPattern();
}
