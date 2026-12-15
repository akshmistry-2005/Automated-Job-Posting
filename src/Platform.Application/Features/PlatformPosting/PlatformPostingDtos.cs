using System.Text;
using System.Text.Json;
using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Application.Features.PlatformPosting;

public sealed record PlatformPublishContext(Job Job, TenantSetting Settings);

public sealed record PlatformPublishResult(
    PlatformPostStatus InitialStatus,
    string ApplyUrl,
    string ListingText,
    string? ExternalUrl);

public interface IPlatformAdapter
{
    JobPlatform Platform { get; }
    Task<PlatformPublishResult> PublishAsync(PlatformPublishContext context, CancellationToken ct = default);
    Task<PlatformPublishResult> UpdateAsync(PlatformPublishContext context, CancellationToken ct = default);
    Task CloseAsync(long jobId, CancellationToken ct = default);
    Task<PlatformPostStatus> GetStatusAsync(long jobId, JobPlatformPost? post, CancellationToken ct = default);
}

public sealed record PlatformPostItemDto(
    JobPlatform Platform,
    string PlatformLabel,
    PlatformPostStatus Status,
    string ApplyUrl,
    string ListingText,
    string? ExternalUrl,
    DateTime? PostedAt,
    string? LastError = null);

public sealed record JobPlatformPostsDto(
    long JobId,
    string JobCode,
    string JobTitle,
    JobStatus JobStatus,
    IReadOnlyList<PlatformPostItemDto> Platforms);

public sealed record MarkPlatformPostedRequest(string? ExternalUrl);

public sealed record AuditLogItemDto(
    long Id,
    string Actor,
    string Action,
    string EntityType,
    string EntityId,
    string? DetailsJson,
    string? Ip,
    DateTime CreatedAt);

public interface IPlatformPostingRepository
{
    Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default);
    Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<JobPlatformPost>> ListPlatformPostsAsync(long jobId, CancellationToken ct = default);
    Task<JobPlatformPost?> GetPlatformPostAsync(long jobId, JobPlatform platform, CancellationToken ct = default);
    Task AddPlatformPostsAsync(IEnumerable<JobPlatformPost> posts, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLogItemDto>> ListRecentAuditLogsAsync(int take = 100, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IPlatformPostingService
{
    Task<JobPlatformPostsDto> GetJobPlatformPostsAsync(long jobId, CancellationToken ct = default);
    Task<PlatformPostItemDto> MarkAsPostedAsync(long jobId, JobPlatform platform, MarkPlatformPostedRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLogItemDto>> ListAuditLogsAsync(int take = 100, CancellationToken ct = default);
}

public static class ApplyLinkBuilder
{
    public static string BuildApplyUrl(string careerSiteBaseUrl, string jobCode, JobPlatform platform)
    {
        var baseUrl = string.IsNullOrWhiteSpace(careerSiteBaseUrl)
            ? "http://localhost:4000"
            : careerSiteBaseUrl.Trim().TrimEnd('/');

        var encodedJob = Uri.EscapeDataString(jobCode.Trim());
        var url = $"{baseUrl}/careers/{encodedJob}";

        return platform switch
        {
            JobPlatform.LINKEDIN => $"{url}/apply?src=linkedin&utm_source=linkedin",
            JobPlatform.NAUKRI => $"{url}?utm_source=naukri&utm_medium=job_listing&utm_campaign={encodedJob}",
            _ => url
        };
    }

    public static string BuildListingText(Job job, TenantSetting settings, JobPlatform platform, string applyUrl)
    {
        var company = string.IsNullOrWhiteSpace(settings.CompanyName) ? "Hiring Company" : settings.CompanyName.Trim();
        var skills = ParseSkills(job.SkillsJson);
        var sb = new StringBuilder();
        sb.AppendLine($"{job.Title} ({job.JobCode}) — {company}");
        sb.AppendLine($"Department: {job.Department} | Role: {job.Designation} | Location: {job.Location}");
        sb.AppendLine($"Experience: {job.YearsExperienceText} | Openings: {job.Vacancies}");
        if (skills.Count > 0)
        {
            sb.AppendLine($"Key Skills: {string.Join(", ", skills)}");
        }

        sb.AppendLine();
        sb.AppendLine(job.DescriptionText.Trim());
        sb.AppendLine();
        sb.AppendLine(platform == JobPlatform.CAREER_PAGE
            ? $"Apply here: {applyUrl}"
            : $"Apply directly on our official Careers Page: {applyUrl}");
        return sb.ToString().Trim();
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
