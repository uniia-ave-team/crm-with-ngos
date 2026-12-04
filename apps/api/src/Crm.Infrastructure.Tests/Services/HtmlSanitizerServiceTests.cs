using System.Text.Json.Nodes;
using Crm.Infrastructure.Services.Security;
using Shouldly;

namespace Crm.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for <see cref="HtmlSanitizerService"/> verifying defense-in-depth HTML sanitization
/// aligned with the rich-text editor allowlist and cell background color wrapper.
/// </summary>
public class HtmlSanitizerServiceTests
{
    private readonly HtmlSanitizerService _service = new();

    [Fact]
    public void SanitizeRichTextShouldPreservePlainTextWithoutCorruptingAmpersands()
    {
        _service.SanitizeRichText("Просто текст & 100%").ShouldBe("Просто текст & 100%");
        _service.SanitizeRichText("ivan@example.org").ShouldBe("ivan@example.org");
        _service.SanitizeRichText("1 234,56").ShouldBe("1 234,56");
    }

    [Fact]
    public void SanitizeRichTextShouldStripScriptsStylesImagesAndEventHandlersWhileKeepingAllowedFormatting()
    {
        string malicious = "<span style=\"color:red\" onclick=\"alert(1)\">а</span><script>alert(1)</script><style>body{display:none}</style><img src=x onerror=alert(1)><svg onload=alert(1)><script>x</script></svg><b class=\"x\" onmouseover=\"x()\">б</b><i>в</i><u>г</u><s>д</s><br>е";

        string sanitized = _service.SanitizeRichText(malicious);

        sanitized.ShouldNotContain("script");
        sanitized.ShouldNotContain("alert");
        sanitized.ShouldNotContain("onerror");
        sanitized.ShouldNotContain("onclick");
        sanitized.ShouldNotContain("style");
        sanitized.ShouldNotContain("svg");
        sanitized.ShouldContain("а");
        sanitized.ShouldContain("<b>б</b>");
        sanitized.ShouldContain("<i>в</i>");
        sanitized.ShouldContain("<u>г</u>");
        sanitized.ShouldContain("<s>д</s>");
        sanitized.ShouldContain("<br>");
    }

    [Fact]
    public void SanitizeRichTextShouldPreserveValidHexBackgroundWrapperAndSanitizeInnerHtml()
    {
        string validWrapped = "  <div style=\"background-color: #FDE2E4\"><b>Фонд</b><script>alert(1)</script><textarea>hidden</textarea><img src=x onerror=alert(1)></div>  ";

        string sanitized = _service.SanitizeRichText(validWrapped);

        sanitized.ShouldBe("<div style=\"background-color: #fde2e4\"><b>Фонд</b></div>");

        // Malicious style attempting CSS injection fails the strict #rrggbb wrapper regex and loses all attributes.
        string cssInjection = "<div style=\"background-color: #fde2e4; background-image: url(javascript:alert(1))\" onclick=\"x()\"><b>Safe</b></div>";
        string sanitizedInjection = _service.SanitizeRichText(cssInjection);

        sanitizedInjection.ShouldNotContain("javascript:");
        sanitizedInjection.ShouldNotContain("background-image");
        sanitizedInjection.ShouldNotContain("onclick");
        sanitizedInjection.ShouldNotContain("style");
        sanitizedInjection.ShouldContain("<b>Safe</b>");
    }

    [Fact]
    public void SanitizeJsonObjectValuesShouldSanitizeStringsAndCloneNonStringsUnchanged()
    {
        var input = new JsonObject
        {
            ["name"] = "<b>NGO</b><script>alert(1)</script>",
            ["plain"] = "R&D",
            ["empty"] = null,
            ["count"] = 42,
        };

        JsonObject sanitized = _service.SanitizeJsonObjectValues(input);

        sanitized["name"]?.GetValue<string>().ShouldBe("<b>NGO</b>");
        sanitized["plain"]?.GetValue<string>().ShouldBe("R&D");
        sanitized["empty"].ShouldBeNull();
        sanitized["count"]?.GetValue<int>().ShouldBe(42);
    }

    [Fact]
    public void SanitizeRichTextShouldPreserveNonBreakingSpacesWithoutHtmlEntityInflation()
    {
        string input = "<b>\u00A0Назва\u00A0колонки\u00A0</b>";

        string sanitized = _service.SanitizeRichText(input);

        sanitized.ShouldBe("<b>\u00A0Назва\u00A0колонки\u00A0</b>");
        sanitized.ShouldNotContain("&nbsp;");
    }
}
