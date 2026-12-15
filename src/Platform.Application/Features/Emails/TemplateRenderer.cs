using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.Emails;

public sealed partial class TemplateRenderer : ITemplateRenderer
{
    private static readonly IReadOnlyList<PlaceholderInfoDto> AllowedPlaceholders =
    [
        new("candidate_name", "Applicant Full Name", "Riya Patel"),
        new("job_title", "Job Title", "Senior .NET Developer"),
        new("job_id", "Job ID", "JOB0001"),
        new("company_name", "Company Setup -> Company Name", "Pravion Technologies"),
        new("years_of_experience", "Job -> Years of Experience", "5-8 years"),
        new("job_description", "Job Description plain text", "Build scalable backend APIs."),
        new("application_reference", "Application Reference", "APP-2026-0001"),
        new("interview_date", "Interview Date (IST)", "15 Dec 2026"),
        new("interview_time", "Interview Time (IST)", "11:00 AM IST"),
        new("interview_mode", "Interview Mode (ONLINE / IN_PERSON)", "ONLINE"),
        new("interview_link", "Google Meet Link", "https://meet.google.com/abc-defg-hij"),
        new("interview_address", "Office Address", "401 Tech Park, Ahmedabad"),
        new("interview_location", "Job Location", "Ahmedabad"),
        new("joining_date", "Offer Joining Date", "04 Jan 2027"),
        new("hr_name", "Company Setup -> HR Name", "Neha Kulkarni"),
        new("hr_email", "Company Setup -> HR Email", "hr@pravion.example")
    ];

    private static readonly HashSet<string> AllowedSet =
        AllowedPlaceholders.Select(p => p.Token).ToHashSet(StringComparer.Ordinal);

    [GeneratedRegex(@"\{\{\s*([^{}]+?)\s*\}\}", RegexOptions.Compiled)]
    private static partial Regex TokenRegex();

    public IReadOnlyList<PlaceholderInfoDto> GetAllowedPlaceholders() => AllowedPlaceholders;

    public IReadOnlyList<string> FindUnknownTokens(string templateText)
    {
        if (string.IsNullOrEmpty(templateText))
        {
            return [];
        }

        var unknown = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in TokenRegex().Matches(templateText))
        {
            var token = match.Groups[1].Value.Trim();
            if (!AllowedSet.Contains(token) && seen.Add(token))
            {
                unknown.Add(token);
            }
        }

        return unknown;
    }

    public string Render(string templateText, IReadOnlyDictionary<string, string?> values, bool htmlEncodeValues = true)
    {
        if (string.IsNullOrEmpty(templateText))
        {
            return string.Empty;
        }

        var unknown = FindUnknownTokens(templateText);
        if (unknown.Count > 0)
        {
            throw new DomainException(
                "UNKNOWN_PLACEHOLDER",
                $"Unknown placeholder token(s): {string.Join(", ", unknown)}.",
                400);
        }

        var rendered = TokenRegex().Replace(templateText, match =>
        {
            var token = match.Groups[1].Value.Trim();
            if (!values.TryGetValue(token, out var value) || string.IsNullOrWhiteSpace(value))
            {
                throw new DomainException(
                    "MISSING_PLACEHOLDER_VALUE",
                    $"Missing value for placeholder '{{{{{token}}}}}'.",
                    400);
            }

            return htmlEncodeValues ? WebUtility.HtmlEncode(value) : SanitizeHeaderValue(value);
        });

        return rendered;
    }

    public string WrapInBrandedLayout(string bodyHtml, TenantSetting settings)
    {
        var company = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(settings.CompanyName) ? "Hiring Team" : settings.CompanyName);
        var footerParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(settings.HrName))
        {
            footerParts.Add(WebUtility.HtmlEncode(settings.HrName));
        }

        if (!string.IsNullOrWhiteSpace(settings.HrEmail))
        {
            footerParts.Add(WebUtility.HtmlEncode(settings.HrEmail));
        }
        else if (!string.IsNullOrWhiteSpace(settings.ContactEmail))
        {
            footerParts.Add(WebUtility.HtmlEncode(settings.ContactEmail));
        }

        if (!string.IsNullOrWhiteSpace(settings.Address))
        {
            footerParts.Add(WebUtility.HtmlEncode(settings.Address));
        }

        var footer = footerParts.Count > 0
            ? string.Join(" &middot; ", footerParts)
            : company;

        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html><body style=\"margin:0;padding:24px;background:#f8fafc;font-family:Arial,Helvetica,sans-serif;color:#0f172a;\">");
        sb.Append("<div style=\"max-width:640px;margin:0 auto;background:#ffffff;border:1px solid #e2e8f0;border-radius:12px;overflow:hidden;\">");
        sb.Append("<div style=\"background:#0f172a;color:#ffffff;padding:20px 24px;\">");
        sb.Append($"<div style=\"font-size:18px;font-weight:700;\">{company}</div>");
        sb.Append("</div>");
        sb.Append($"<div style=\"padding:24px;line-height:1.6;font-size:15px;\">{bodyHtml}</div>");
        sb.Append($"<div style=\"background:#f1f5f9;color:#475569;padding:14px 24px;font-size:12px;border-top:1px solid #e2e8f0;\">{footer}</div>");
        sb.Append("</div></body></html>");
        return sb.ToString();
    }

    public static (string Name, string Subject, string BodyHtml) GetDefaultTemplate(EmailTemplateType type) => type switch
    {
        EmailTemplateType.ApplicantConfirmation => (
            "Applicant Confirmation",
            "Application Received — {{job_title}} ({{job_id}})",
            "<p>Dear {{candidate_name}},</p><p>Thank you for applying for <strong>{{job_title}}</strong> ({{job_id}}) at {{company_name}}. Your application reference is <strong>{{application_reference}}</strong>.</p><p>We will review your profile and get back to you soon.</p><p>Best regards,<br/>{{hr_name}}<br/>{{hr_email}}</p>"),
        EmailTemplateType.Shortlist => (
            "Shortlist Notification",
            "Shortlisted for {{job_title}} ({{job_id}}) — {{company_name}}",
            "<p>Dear {{candidate_name}},</p><p>Congratulations! Your application ({{application_reference}}) for <strong>{{job_title}}</strong> ({{job_id}}) at {{company_name}} has been shortlisted.</p><p>Our hiring team will contact you shortly regarding next steps.</p><p>Best regards,<br/>{{hr_name}}<br/>{{hr_email}}</p>"),
        EmailTemplateType.Interview => (
            "Interview Invite",
            "Interview Scheduled — {{job_title}} ({{job_id}}) on {{interview_date}}",
            "<p>Dear {{candidate_name}},</p><p>Your interview for <strong>{{job_title}}</strong> ({{job_id}}) at {{company_name}} is scheduled as follows:</p><ul><li>Date: {{interview_date}}</li><li>Time: {{interview_time}}</li><li>Mode: {{interview_mode}}</li><li>Where: {{interview_location}}</li></ul><p>Best regards,<br/>{{hr_name}}<br/>{{hr_email}}</p>"),
        EmailTemplateType.OfferLetter => (
            "Offer Letter",
            "Offer of Employment — {{job_title}} at {{company_name}}",
            "<p>Dear {{candidate_name}},</p><p>We are delighted to offer you the position of <strong>{{job_title}}</strong> ({{job_id}}) at {{company_name}}, with a tentative joining date of {{joining_date}}.</p><p>Best regards,<br/>{{hr_name}}<br/>{{hr_email}}</p>"),
        _ => throw new DomainException("INVALID_TEMPLATE_TYPE", "Unsupported email template type.", 400)
    };

    private static string SanitizeHeaderValue(string input) =>
        input.Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal)
            .Trim();
}
