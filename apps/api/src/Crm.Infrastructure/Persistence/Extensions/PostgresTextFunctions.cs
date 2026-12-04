namespace Crm.Infrastructure.Persistence.Extensions;

/// <summary>
/// Declares EF Core database-function stubs for PostgreSQL text helpers applied to stored rich-text values.
/// </summary>
public static class PostgresTextFunctions
{
    private const string ExceptionMessage = "This method is for EF Core LINQ queries only.";

    /// <summary>
    /// Reduces a stored rich-text value (inline formatting tags, line breaks, and the cell background wrapper)
    /// to the plain text a person sees, via the PostgreSQL <c>crm_plain_text</c> function.
    /// </summary>
    /// <param name="value">The stored text value, possibly holding formatting markup.</param>
    /// <returns>The value without markup and with HTML entities decoded (SQL translation only).</returns>
    public static string? PlainText(string? value)
        => throw new NotSupportedException(ExceptionMessage);
}
