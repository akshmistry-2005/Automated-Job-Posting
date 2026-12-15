using System.Security;
using System.Text.Json;
using System.Text.RegularExpressions;
using Platform.Application.Features.Emails;
using Platform.Application.Features.PlatformPosting;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.LinkedIn;

public sealed partial class LinkedInTemplateRenderer
{
    private static readonly IReadOnlyList<PlaceholderInfoDto> AllowedPlaceholders =
    [
        new("job_id", "Job -> Job ID", "JOB0001"),
        new("job_title", "Job -> Title", "Senior .NET Developer"),
        new("job_designation", "Job -> Designation", "Software Engineer II"),
        new("years_of_experience", "Job -> Years of Experience", "5-8 years"),
        new("location", "Job -> Location", "Vadodara"),
        new("department", "Job -> Department", "Engineering"),
        new("vacancies", "Job -> Vacancies", "3"),
        new("skills", "Job -> Key Skills", ".NET, MySQL, Angular"),
        new("company_name", "Company Setup -> Company Name", "Pravion Technologies"),
        new("apply_url", "Tracked LinkedIn Apply URL (with src=linkedin)", "http://localhost:4000/careers/JOB0001?src=linkedin")
    ];

    private static readonly HashSet<string> AllowedSet =
        AllowedPlaceholders.Select(p => p.Token).ToHashSet(StringComparer.Ordinal);

    [GeneratedRegex(@"\{\{\s*([^{}]+?)\s*\}\}", RegexOptions.Compiled)]
    private static partial Regex TokenRegex();

    public IReadOnlyList<PlaceholderInfoDto> GetAllowedPlaceholders() => AllowedPlaceholders;

    public static LinkedInVisualConfigDto DefaultVisualConfig() =>
        new(
            BackgroundStart: "#0f172a",
            BackgroundEnd: "#1e3a8a",
            AccentColor: "#f97316",
            BadgeText: "WE'RE HIRING",
            FooterText: "Apply now using the link in post",
            ShowDepartment: true,
            ShowSkills: true,
            UseCustomSvg: false);

    public static string DefaultCaptionTemplate() =>
        """
        We're hiring! {{company_name}} is looking for a {{job_title}} ({{job_id}}).

        Designation: {{job_designation}}
        Experience: {{years_of_experience}}
        Location: {{location}}
        Department: {{department}}
        Skills: {{skills}}

        Apply here: {{apply_url}}
        """;

    public static string BuildSvgFromVisualConfig(LinkedInVisualConfigDto config)
    {
        var bgStart = SafeColor(config.BackgroundStart, "#0f172a");
        var bgEnd = SafeColor(config.BackgroundEnd, "#1e3a8a");
        var accent = SafeColor(config.AccentColor, "#f97316");
        var badge = SecurityElement.Escape(string.IsNullOrWhiteSpace(config.BadgeText) ? "WE'RE HIRING" : config.BadgeText.Trim());
        var footer = SecurityElement.Escape(string.IsNullOrWhiteSpace(config.FooterText) ? "Apply now using the link in post" : config.FooterText.Trim());

        var deptBlock = config.ShowDepartment
            ? """<text x="64" y="162" fill="#cbd5e1" font-family="Arial, Helvetica, sans-serif" font-size="22" font-weight="600">{{company_name}}  •  {{department}}</text>"""
            : """<text x="64" y="162" fill="#cbd5e1" font-family="Arial, Helvetica, sans-serif" font-size="22" font-weight="600">{{company_name}}</text>""";

        var skillsBlock = config.ShowSkills
            ? """
              <rect x="64" y="486" width="1072" height="52" rx="10" fill="rgba(255,255,255,0.08)" stroke="rgba(255,255,255,0.16)" stroke-width="1"/>
              <text x="86" y="519" fill="#e2e8f0" font-family="Arial, Helvetica, sans-serif" font-size="20" font-weight="600">Skills: {{skills}}</text>
              """
            : string.Empty;

        return $$$"""
        <svg xmlns="http://www.w3.org/2000/svg" width="1200" height="627" viewBox="0 0 1200 627">
          <defs>
            <linearGradient id="bgGrad" x1="0%" y1="0%" x2="100%" y2="100%">
              <stop offset="0%" stop-color="{{{bgStart}}}"/>
              <stop offset="100%" stop-color="{{{bgEnd}}}"/>
            </linearGradient>
          </defs>
          <rect width="1200" height="627" fill="url(#bgGrad)"/>
          <circle cx="1110" cy="90" r="170" fill="rgba(255,255,255,0.05)"/>
          <circle cx="1050" cy="570" r="140" fill="rgba(255,255,255,0.04)"/>
          <rect x="0" y="0" width="12" height="627" fill="{{{accent}}}"/>

          <!-- Top Badge + Job ID Pill -->
          <rect x="64" y="56" width="210" height="44" rx="22" fill="{{{accent}}}"/>
          <text x="169" y="85" text-anchor="middle" fill="#ffffff" font-family="Arial, Helvetica, sans-serif" font-size="18" font-weight="700" letter-spacing="1.5">{{{badge}}}</text>

          <rect x="936" y="56" width="200" height="44" rx="8" fill="rgba(255,255,255,0.12)" stroke="rgba(255,255,255,0.28)" stroke-width="1.5"/>
          <text x="1036" y="85" text-anchor="middle" fill="#ffffff" font-family="Consolas, monospace" font-size="20" font-weight="700">{{job_id}}</text>

          <!-- Company & Job Title -->
          {{{deptBlock}}}
          <text x="64" y="232" fill="#ffffff" font-family="Arial, Helvetica, sans-serif" font-size="48" font-weight="800">{{job_title}}</text>
          <text x="64" y="276" fill="#93c5fd" font-family="Arial, Helvetica, sans-serif" font-size="26" font-weight="600">{{job_designation}}</text>

          <!-- 4 Detail Cards -->
          <rect x="64" y="322" width="252" height="132" rx="12" fill="rgba(255,255,255,0.10)" stroke="rgba(255,255,255,0.20)" stroke-width="1"/>
          <text x="86" y="362" fill="#94a3b8" font-family="Arial, Helvetica, sans-serif" font-size="15" font-weight="700" letter-spacing="1">JOB ID</text>
          <text x="86" y="410" fill="#ffffff" font-family="Consolas, monospace" font-size="28" font-weight="700">{{job_id}}</text>

          <rect x="337" y="322" width="252" height="132" rx="12" fill="rgba(255,255,255,0.10)" stroke="rgba(255,255,255,0.20)" stroke-width="1"/>
          <text x="359" y="362" fill="#94a3b8" font-family="Arial, Helvetica, sans-serif" font-size="15" font-weight="700" letter-spacing="1">DESIGNATION</text>
          <text x="359" y="410" fill="#ffffff" font-family="Arial, Helvetica, sans-serif" font-size="18" font-weight="700">{{job_designation}}</text>

          <rect x="610" y="322" width="252" height="132" rx="12" fill="rgba(255,255,255,0.10)" stroke="rgba(255,255,255,0.20)" stroke-width="1"/>
          <text x="632" y="362" fill="#94a3b8" font-family="Arial, Helvetica, sans-serif" font-size="15" font-weight="700" letter-spacing="1">EXPERIENCE</text>
          <text x="632" y="410" fill="#ffffff" font-family="Arial, Helvetica, sans-serif" font-size="25" font-weight="700">{{years_of_experience}}</text>

          <rect x="883" y="322" width="253" height="132" rx="12" fill="rgba(255,255,255,0.10)" stroke="rgba(255,255,255,0.20)" stroke-width="1"/>
          <text x="905" y="362" fill="#94a3b8" font-family="Arial, Helvetica, sans-serif" font-size="15" font-weight="700" letter-spacing="1">LOCATION</text>
          <text x="905" y="410" fill="#ffffff" font-family="Arial, Helvetica, sans-serif" font-size="24" font-weight="700">{{location}}</text>

          {{{skillsBlock}}}

          <!-- Footer CTA -->
          <text x="64" y="586" fill="#cbd5e1" font-family="Arial, Helvetica, sans-serif" font-size="20" font-weight="600">{{{footer}}}</text>
          <text x="1136" y="586" text-anchor="end" fill="#ffffff" font-family="Arial, Helvetica, sans-serif" font-size="20" font-weight="700">{{vacancies}} Opening(s)</text>
        </svg>
        """;
    }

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

    public string RenderCaption(string captionTemplate, IReadOnlyDictionary<string, string?> values)
    {
        ValidateTokens(captionTemplate);
        return TokenRegex().Replace(captionTemplate, match =>
        {
            var token = match.Groups[1].Value.Trim();
            return values.TryGetValue(token, out var value) && !string.IsNullOrWhiteSpace(value)
                ? value.Trim()
                : string.Empty;
        }).Trim();
    }

    public string RenderSvg(string svgTemplate, IReadOnlyDictionary<string, string?> values)
    {
        ValidateTokens(svgTemplate);
        return TokenRegex().Replace(svgTemplate, match =>
        {
            var token = match.Groups[1].Value.Trim();
            var raw = values.TryGetValue(token, out var value) && !string.IsNullOrWhiteSpace(value)
                ? value.Trim()
                : string.Empty;
            var maxLen = token switch
            {
                "job_title" => 42,
                "job_designation" => 28,
                "location" => 24,
                "years_of_experience" => 20,
                "skills" => 80,
                _ => 48
            };
            if (raw.Length > maxLen)
            {
                raw = raw[..(maxLen - 3)] + "...";
            }

            return SecurityElement.Escape(raw) ?? string.Empty;
        });
    }

    public static Dictionary<string, string?> BuildPlaceholderValues(Job job, TenantSetting? settings, string applyUrl)
    {
        var skills = ParseSkills(job.SkillsJson);
        return new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["job_id"] = job.JobCode,
            ["job_title"] = job.Title,
            ["job_designation"] = job.Designation,
            ["years_of_experience"] = job.YearsExperienceText,
            ["location"] = job.Location,
            ["department"] = job.Department,
            ["vacancies"] = job.Vacancies.ToString(),
            ["skills"] = skills.Count > 0 ? string.Join(", ", skills) : "General",
            ["company_name"] = string.IsNullOrWhiteSpace(settings?.CompanyName) ? "Hiring Company" : settings.CompanyName.Trim(),
            ["apply_url"] = applyUrl
        };
    }

    public static Dictionary<string, string?> BuildSampleValues(TenantSetting? settings)
    {
        var baseUrl = string.IsNullOrWhiteSpace(settings?.CareerSiteBaseUrl)
            ? "http://localhost:4000"
            : settings.CareerSiteBaseUrl.Trim();
        var applyUrl = ApplyLinkBuilder.BuildApplyUrl(baseUrl, "JOB0001", JobPlatform.LINKEDIN);

        return new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["job_id"] = "JOB0001",
            ["job_title"] = "Senior .NET Developer",
            ["job_designation"] = "Software Engineer II",
            ["years_of_experience"] = "5-8 years",
            ["location"] = "Vadodara",
            ["department"] = "Engineering",
            ["vacancies"] = "3",
            ["skills"] = ".NET, MySQL, Angular",
            ["company_name"] = string.IsNullOrWhiteSpace(settings?.CompanyName) ? "Pravion Technologies" : settings.CompanyName.Trim(),
            ["apply_url"] = applyUrl
        };
    }

    private void ValidateTokens(string templateText)
    {
        var unknown = FindUnknownTokens(templateText);
        if (unknown.Count > 0)
        {
            throw new DomainException(
                "UNKNOWN_PLACEHOLDER",
                $"Unknown placeholder token(s): {string.Join(", ", unknown)}.",
                400);
        }
    }

    private static string SafeColor(string? input, string fallback)
    {
        var trimmed = input?.Trim() ?? string.Empty;
        return Regex.IsMatch(trimmed, "^#[0-9a-fA-F]{6}$") ? trimmed : fallback;
    }

    private static List<string> ParseSkills(string skillsJson)
    {
        try
        {
            return JsonSerializer.Deserialize<List<string>>(skillsJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
