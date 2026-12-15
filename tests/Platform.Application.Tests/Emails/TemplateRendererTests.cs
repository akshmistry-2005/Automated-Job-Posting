using FluentAssertions;
using Platform.Application.Features.Emails;
using Platform.Domain.Exceptions;

namespace Platform.Application.Tests.Emails;

public sealed class TemplateRendererTests
{
    private readonly TemplateRenderer _sut = new();

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-01")]
    [Trait("Requirement", "FR-TPL-03")]
    [Trait("Requirement", "NFR-SEC-03")]
    public void Should_ReplaceKnownTokensAndHtmlEncodeValues_When_RenderingTemplate()
    {
        // Arrange
        const string template = "<p>Hello {{candidate_name}}, welcome for {{job_title}} ({{job_id}}).</p>";
        var values = new Dictionary<string, string?>
        {
            ["candidate_name"] = "<script>alert(1)</script>Riya",
            ["job_title"] = "Senior .NET & Angular",
            ["job_id"] = "JOB0007"
        };

        // Act
        var rendered = _sut.Render(template, values, htmlEncodeValues: true);

        // Assert
        rendered.Should().Contain("&lt;script&gt;alert(1)&lt;/script&gt;Riya");
        rendered.Should().NotContain("<script>");
        rendered.Should().Contain("Senior .NET &amp; Angular");
        rendered.Should().Contain("JOB0007");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-02")]
    [Trait("Requirement", "FR-TPL-03")]
    public void Should_DetectUnknownTokens_When_ValidatingTemplateText()
    {
        // Arrange
        const string template = "<p>Hi {{candidate_name}}, see {{foo}} and {{bar}}</p>";

        // Act
        var unknown = _sut.FindUnknownTokens(template);

        // Assert
        unknown.Should().BeEquivalentTo(["foo", "bar"]);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-03")]
    [Trait("Requirement", "BR-10")]
    public void Should_BlockSendAndNameMissingPlaceholder_When_TokenValueIsMissing()
    {
        // Arrange
        const string template = "<p>Join here: {{interview_link}}</p>";
        var values = new Dictionary<string, string?>
        {
            ["interview_link"] = null
        };

        // Act
        var act = () => _sut.Render(template, values);

        // Assert
        var ex = act.Should().Throw<DomainException>().Which;
        ex.HttpStatus.Should().Be(400);
        ex.Message.Should().Contain("interview_link");
    }
}
