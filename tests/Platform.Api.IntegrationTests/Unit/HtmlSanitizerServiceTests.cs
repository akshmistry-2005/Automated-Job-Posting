using FluentAssertions;
using Platform.Infrastructure.Security;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class HtmlSanitizerServiceTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-JOB-07")]
    [Trait("Requirement", "FR-JOB-09")]
    [Trait("Requirement", "NFR-SEC-03")]
    public void Should_StripScriptsEventHandlersAndJavascriptLinksWhileKeepingSafeTags_When_SanitizingHtml()
    {
        // Arrange
        var sanitizer = new HtmlSanitizerService();
        const string dirty = """
            <p>We are hiring <strong>Senior Developers</strong>.</p>
            <ul><li>Build APIs</li></ul>
            <img src="x" onerror="alert(1)" />
            <a href="javascript:alert(2)">Click</a>
            <script>alert('xss')</script>
            """;

        // Act
        var clean = sanitizer.Sanitize(dirty);
        var plain = sanitizer.ToPlainText(clean);

        // Assert
        clean.Should().Contain("<p>");
        clean.Should().Contain("<strong>Senior Developers</strong>");
        clean.Should().Contain("<ul><li>Build APIs</li></ul>");
        clean.Should().NotContainEquivalentOf("<script");
        clean.Should().NotContainEquivalentOf("onerror");
        clean.Should().NotContainEquivalentOf("javascript:");
        plain.Should().Contain("Senior Developers");
        plain.Should().NotContain("<p>");
    }
}
