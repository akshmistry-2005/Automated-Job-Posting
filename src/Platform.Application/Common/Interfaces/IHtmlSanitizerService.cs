namespace Platform.Application.Common.Interfaces;

public interface IHtmlSanitizerService
{
    string Sanitize(string html);
    string ToPlainText(string html);
}
