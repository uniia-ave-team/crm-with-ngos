using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Crm.Application.Exceptions;
using Crm.Domain.Exceptions;
using Crm.Domain.Resources;

namespace Crm.Architecture.Tests;

/// <summary>
/// Verifies structural invariants of the client-error localization system:
/// sequential <c>str00000</c> resource naming without gaps, 1-to-1 parity between
/// <see cref="ErrorCodes"/>, <c>Messages.resx</c>, and <see cref="Messages"/>,
/// and <see cref="ILocalizableError"/> implementation across all domain/application exception types.
/// </summary>
public sealed partial class ResourceLocalizationTests
{
    private static readonly Assembly[] BusinessExceptionAssemblies =
    [
        typeof(DomainValidationException).Assembly,
        typeof(UserOperationException).Assembly,
    ];

    [Fact]
    public void EmbeddedResourceKeysShouldFollowSequentialZeroPaddedConventionWithoutGaps()
    {
        Dictionary<string, string?> entries = GetEmbeddedResourceEntries();

        Assert.NotEmpty(entries);

        List<string> invalidKeys = [.. entries.Keys.Where(k => !ResourceKeyPattern().IsMatch(k))];
        Assert.True(
            invalidKeys.Count == 0,
            $"Resource keys not matching '^str\\d{{5}}$': {string.Join(", ", invalidKeys)}");

        List<string> emptyValues = [.. entries.Where(kvp => string.IsNullOrWhiteSpace(kvp.Value)).Select(kvp => kvp.Key)];
        Assert.True(
            emptyValues.Count == 0,
            $"Resource keys with empty values: {string.Join(", ", emptyValues)}");

        List<string> sortedKeys = [.. entries.Keys.OrderBy(k => k, StringComparer.Ordinal)];
        for (int i = 0; i < sortedKeys.Count; i++)
        {
            string expected = $"str{i:D5}";
            Assert.Equal(expected, sortedKeys[i]);
        }
    }

    [Fact]
    public void ErrorCodesShouldMatchEmbeddedResourcesOneToOne()
    {
        Dictionary<string, string?> resources = GetEmbeddedResourceEntries();
        FieldInfo[] errorCodeFields = GetErrorCodeFields();

        Assert.NotEmpty(errorCodeFields);

        List<string> duplicateValues = [
            .. errorCodeFields
                .GroupBy(f => (string)f.GetRawConstantValue()!, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .Select(g => $"{g.Key}: {string.Join(", ", g.Select(f => f.Name))}"),
        ];
        Assert.True(
            duplicateValues.Count == 0,
            $"Duplicate ErrorCodes values found: {string.Join("; ", duplicateValues)}");

        HashSet<string> errorCodeValues = [.. errorCodeFields.Select(f => (string)f.GetRawConstantValue()!)];
        HashSet<string> resourceKeys = [.. resources.Keys];

        List<string> missingInResx = [.. errorCodeValues.Except(resourceKeys, StringComparer.Ordinal)];
        Assert.True(
            missingInResx.Count == 0,
            $"ErrorCodes referencing missing Messages.resx keys: {string.Join(", ", missingInResx)}");

        List<string> missingInErrorCodes = [.. resourceKeys.Except(errorCodeValues, StringComparer.Ordinal)];
        Assert.True(
            missingInErrorCodes.Count == 0,
            $"Messages.resx keys without a matching ErrorCodes constant: {string.Join(", ", missingInErrorCodes)}");

        foreach (string key in resourceKeys)
        {
            Assert.False(
                string.IsNullOrWhiteSpace(Messages.ResourceManager.GetString(key, CultureInfo.InvariantCulture)),
                $"Messages.ResourceManager returned empty for '{key}'.");
        }
    }

    [Fact]
    public void AllBusinessExceptionTypesShouldImplementILocalizableError()
    {
        List<Type> exceptionTypes = [
            .. BusinessExceptionAssemblies
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(Exception).IsAssignableFrom(t)),
        ];

        Assert.NotEmpty(exceptionTypes);

        List<string> nonLocalizable = [
            .. exceptionTypes
                .Where(t => !typeof(ILocalizableError).IsAssignableFrom(t))
                .Select(t => t.FullName ?? t.Name),
        ];

        Assert.True(
            nonLocalizable.Count == 0,
            $"Business exception types missing ILocalizableError: {string.Join(", ", nonLocalizable)}");
    }

    [Fact]
    public void SatelliteResourceCulturesShouldMatchDefaultKeysAndPlaceholders()
    {
        Dictionary<string, string?> defaultEntries = GetEmbeddedResourceEntries();
        CultureInfo defaultCulture = ErrorMessageResolver.GetDefaultCulture();

        List<CultureInfo> satelliteCultures = [
            .. ErrorMessageResolver.GetAvailableCultures()
                .Where(c => !string.Equals(c.Name, defaultCulture.Name, StringComparison.OrdinalIgnoreCase)),
        ];

        Assert.NotEmpty(satelliteCultures);

        foreach (CultureInfo culture in satelliteCultures)
        {
            var resourceSet = Messages.ResourceManager.GetResourceSet(
                culture,
                createIfNotExists: true,
                tryParents: false);

            Assert.True(
                resourceSet is not null,
                $"Satellite resource culture '{culture.Name}' was discovered but its ResourceSet could not be loaded.");

            var satelliteEntries = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (DictionaryEntry entry in resourceSet)
            {
                string key = (string)entry.Key;
                string? value = entry.Value as string;

                Assert.True(
                    defaultEntries.ContainsKey(key),
                    $"Satellite resource culture '{culture.Name}' defines unknown key '{key}'.");
                Assert.False(
                    string.IsNullOrWhiteSpace(value),
                    $"Satellite resource culture '{culture.Name}' has empty value for key '{key}'.");

                satelliteEntries[key] = value;
            }

            List<string> missingKeys = [.. defaultEntries.Keys.Except(satelliteEntries.Keys, StringComparer.Ordinal)];
            Assert.True(
                missingKeys.Count == 0,
                $"Satellite resource culture '{culture.Name}' is missing keys: {string.Join(", ", missingKeys)}");

            foreach ((string key, string? defaultValue) in defaultEntries)
            {
                string[] expectedPlaceholders = ExtractPlaceholders(defaultValue);
                string[] actualPlaceholders = ExtractPlaceholders(satelliteEntries[key]);

                Assert.True(
                    expectedPlaceholders.SequenceEqual(actualPlaceholders, StringComparer.Ordinal),
                    $"Placeholder mismatch in culture '{culture.Name}' for key '{key}': expected [{string.Join(", ", expectedPlaceholders)}], got [{string.Join(", ", actualPlaceholders)}].");
            }
        }
    }

    private static Dictionary<string, string?> GetEmbeddedResourceEntries()
    {
        var resourceSet = Messages.ResourceManager.GetResourceSet(
            CultureInfo.InvariantCulture,
            createIfNotExists: true,
            tryParents: false);

        Assert.NotNull(resourceSet);

        var result = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in resourceSet)
        {
            result[(string)entry.Key] = entry.Value as string;
        }

        return result;
    }

    private static FieldInfo[] GetErrorCodeFields()
        => [
            .. typeof(ErrorCodes)
                .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(f => f is { IsLiteral: true, IsInitOnly: false } && f.FieldType == typeof(string)),
        ];

    private static string[] ExtractPlaceholders(string? template)
        => [
            .. PlaceholderPattern()
                .Matches(template ?? string.Empty)
                .Select(m => m.Value)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(v => v, StringComparer.Ordinal),
        ];

    [GeneratedRegex(@"^str\d{5}$", RegexOptions.CultureInvariant)]
    private static partial Regex ResourceKeyPattern();

    [GeneratedRegex(@"\{\d+\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderPattern();
}
