using Crm.Infrastructure.Persistence.Extensions;
using Shouldly;

namespace Crm.Infrastructure.Tests.Extensions;

/// <summary>
/// Verifies PostgreSQL-specific <c>ILIKE</c> escaping and <c>to_tsvector</c> sanitization helpers.
/// </summary>
public class PostgresSearchStringExtensionsTests
{
    [Theory]
    [InlineData("john", "%john%")]
    [InlineData("100%", "%100\\%%")]
    [InlineData("first_name", "%first\\_name%")]
    [InlineData("a\\b", "%a\\\\b%")]
    public void ToContainsLikePatternWhenValidTermShouldEscapeAndWrap(string term, string expected)
    {
        // Act
        var result = term.ToContainsLikePattern();

        // Assert
        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToContainsLikePatternWhenNullOrWhitespaceShouldReturnEmpty(string? term)
    {
        // Act
        var result = term.ToContainsLikePattern();

        // Assert
        result.ShouldBe(string.Empty);
    }

    [Theory]
    [InlineData("ivan@example.org", "ivan@example.org")]
    [InlineData("2026-11-27", "2026-11-27")]
    [InlineData("10.5", "10.5")]
    [InlineData("yavir.app", "yavir.app")]
    [InlineData("  O'Brien\\Kyiv  ", "O Brien Kyiv")]
    public void SanitizeForTsVectorWithValidTermShouldPreserveTokensAndReplaceQuotesAndBackslashes(string searchTerm, string expected)
    {
        searchTerm.SanitizeForTsVector().ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("'''\\\\\\")]
    public void SanitizeForTsVectorWithBlankOrQuoteOnlyInputShouldReturnNull(string? searchTerm)
    {
        searchTerm.SanitizeForTsVector().ShouldBeNull();
    }
}
