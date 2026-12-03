using System.Text.Json.Nodes;

namespace Crm.Application.Interfaces;

/// <summary>
/// Provides server-side HTML sanitization aligned with the rich-text editor allowlist
/// as defense-in-depth against stored cross-site scripting (XSS) in custom table cells,
/// column names, template field definitions, and user custom field payloads.
/// </summary>
public interface IHtmlSanitizerService
{
    /// <summary>
    /// Sanitizes an HTML or plain-text string, stripping scripts, styles, event handlers,
    /// and disallowed markup while preserving safe inline formatting and validated hex cell background wrappers.
    /// Plain text without HTML tags is returned unchanged.
    /// </summary>
    /// <param name="input">The raw user-supplied string.</param>
    /// <returns>The sanitized string.</returns>
    string SanitizeRichText(string input);

    /// <summary>
    /// Returns a copy of <paramref name="data"/> with every string property value sanitized via <see cref="SanitizeRichText"/>.
    /// Non-string and null values are cloned unchanged so downstream schema validation can report type errors accurately.
    /// </summary>
    /// <param name="data">The incoming JSON payload object.</param>
    /// <returns>A sanitized <see cref="JsonObject"/> instance.</returns>
    JsonObject SanitizeJsonObjectValues(JsonObject data);
}
