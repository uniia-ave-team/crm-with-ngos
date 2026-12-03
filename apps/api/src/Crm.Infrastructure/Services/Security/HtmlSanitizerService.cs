using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Crm.Application.Interfaces;
using Ganss.Xss;

namespace Crm.Infrastructure.Services.Security;

/// <summary>
/// Thread-safe implementation of <see cref="IHtmlSanitizerService"/> backed by <see cref="HtmlSanitizer"/>,
/// aligned with the frontend rich-text editor allowlist (<c>b</c>, <c>i</c>, <c>u</c>, <c>s</c>, <c>br</c>,
/// formatting synonyms, basic block elements, and strict <c>#rrggbb</c> cell background wrappers).
/// </summary>
public sealed partial class HtmlSanitizerService : IHtmlSanitizerService
{
    private static readonly FrozenSet<string> DroppedContentTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "SCRIPT",
        "STYLE",
        "TEMPLATE",
        "NOSCRIPT",
        "IFRAME",
        "OBJECT",
        "EMBED",
        "SVG",
        "MATH",
        "TITLE",
        "TEXTAREA",
        "XMP",
        "NOEMBED",
        "NOFRAMES",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly string[] AllowedRichTextTags =
    [
        "b",
        "strong",
        "i",
        "em",
        "u",
        "ins",
        "s",
        "strike",
        "del",
        "br",
        "div",
        "p",
        "li",
    ];

    [ThreadStatic]
    private static HtmlSanitizer? threadSanitizer;

    /// <inheritdoc />
    public string SanitizeRichText(string input)
    {
        if (string.IsNullOrEmpty(input) || !input.Contains('<', StringComparison.Ordinal))
        {
            return input;
        }

        string trimmedInput = input.Trim();
        Match backgroundMatch = BackgroundWrapperRegex().Match(trimmedInput);
        if (backgroundMatch.Success)
        {
            string backgroundHex = backgroundMatch.Groups[1].Value.ToLowerInvariant();
            string innerHtml = backgroundMatch.Groups[2].Value;
            string sanitizedInner = SanitizeFragment(innerHtml);
            return $"<div style=\"background-color: {backgroundHex}\">{sanitizedInner}</div>";
        }

        return SanitizeFragment(input);
    }

    /// <inheritdoc />
    public JsonObject SanitizeJsonObjectValues(JsonObject data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var sanitized = new JsonObject();
        foreach (var (key, node) in data)
        {
            string? rawValue = null;
            bool isString = node is JsonValue jsonValue
                && jsonValue.GetValueKind() == JsonValueKind.String
                && jsonValue.TryGetValue(out rawValue);

            sanitized[key] = isString
                ? JsonValue.Create(SanitizeRichText(rawValue!))
                : node?.DeepClone();
        }

        return sanitized;
    }

    private static HtmlSanitizer CreateSanitizer()
    {
        var sanitizer = new HtmlSanitizer
        {
            KeepChildNodes = true,
            AllowDataAttributes = false,
        };

        sanitizer.AllowedTags.Clear();
        foreach (string tag in AllowedRichTextTags)
        {
            sanitizer.AllowedTags.Add(tag);
        }

        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedCssProperties.Clear();
        sanitizer.AllowedSchemes.Clear();
        sanitizer.AllowedAtRules.Clear();

        sanitizer.RemovingTag += static (_, e) =>
        {
            if (DroppedContentTags.Contains(e.Tag.TagName))
            {
                e.Tag.Remove();
                e.Cancel = true;
            }
        };

        return sanitizer;
    }

    [GeneratedRegex(
        @"^<div style=""background-color:\s*(#[0-9a-fA-F]{6});?"">([\s\S]*)</div>$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BackgroundWrapperRegex();

    private static string SanitizeFragment(string html)
        => string.IsNullOrEmpty(html) || !html.Contains('<', StringComparison.Ordinal)
            ? html
            : (threadSanitizer ??= CreateSanitizer()).Sanitize(html);
}
