using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.LinkedIn;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.Jobs;

public sealed partial class JobService : IJobService
{
    private const string JobCounterKey = "JOB";

    private readonly IJobRepository _jobRepository;
    private readonly ICounterService _counterService;
    private readonly IHtmlSanitizerService _sanitizer;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;
    private readonly ILinkedInAutoPostService? _linkedInAutoPostService;

    public JobService(
        IJobRepository jobRepository,
        ICounterService counterService,
        IHtmlSanitizerService sanitizer,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock,
        ILinkedInAutoPostService? linkedInAutoPostService = null)
    {
        _jobRepository = jobRepository;
        _counterService = counterService;
        _sanitizer = sanitizer;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
        _linkedInAutoPostService = linkedInAutoPostService;
    }

    public async Task<NextJobIdDto> GetNextJobIdAsync(CancellationToken ct = default)
    {
        var tenant = await RequireTenantAsync(ct);
        var current = await _jobRepository.PeekCurrentCounterAsync(JobCounterKey, ct);
        return new NextJobIdDto(Job.FormatJobCode(current + 1, tenant.JobIdPadWidth));
    }

    public async Task<IReadOnlyList<JobSummaryAdminDto>> ListJobsAsync(CancellationToken ct = default)
    {
        var jobs = await _jobRepository.ListAdminJobsAsync(ct);
        return jobs.Select(ToSummaryDto).ToList();
    }

    public async Task<JobDetailAdminDto> GetJobAsync(long id, CancellationToken ct = default)
    {
        var job = await RequireJobAsync(id, ct);
        return ToDetailDto(job);
    }

    public async Task<JobDetailAdminDto> CreateDraftAsync(
        CreateOrUpdateJobRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("UNAUTHORIZED", "Tenant context is required.", 401);
        var tenant = await RequireTenantAsync(ct);

        var (cleanHtml, plainText) = SanitizeDescription(request.DescriptionHtml);
        var skills = NormalizeSkills(request.Skills);
        var platforms = request.Platforms.Distinct().ToList();
        var (expMin, expMax) = ParseExperienceRange(request.YearsOfExperience);

        var sequence = await _counterService.NextAsync(tenantId, JobCounterKey, ct);
        var jobCode = Job.FormatJobCode(sequence, tenant.JobIdPadWidth);

        var job = new Job
        {
            TenantId = tenantId,
            JobCode = jobCode,
            PostingDate = request.PostingDate,
            Title = request.Title.Trim(),
            Department = request.Department.Trim(),
            Designation = request.Designation.Trim(),
            Location = request.Location.Trim(),
            YearsExperienceText = request.YearsOfExperience.Trim(),
            ExpMin = expMin,
            ExpMax = expMax,
            Vacancies = request.Vacancies,
            SkillsJson = JsonSerializer.Serialize(skills),
            DescriptionHtml = cleanHtml,
            DescriptionText = plainText,
            PlatformsJson = JsonSerializer.Serialize(platforms.Select(p => p.ToString())),
            Status = JobStatus.DRAFT,
            UpdatedAt = _clock.UtcNow
        };

        await _jobRepository.AddJobAsync(job, ct);
        await _jobRepository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "JOB_DRAFT_CREATED",
            "Job",
            job.JobCode,
            new { job.Id, job.Title },
            ip,
            ct);

        return ToDetailDto(job);
    }

    public async Task<JobDetailAdminDto> UpdateJobAsync(
        long id,
        CreateOrUpdateJobRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var job = await RequireJobAsync(id, ct);
        if (job.Status == JobStatus.CLOSED)
        {
            throw new DomainException("JOB_CLOSED", "Closed jobs cannot be edited.", 409);
        }

        var (cleanHtml, plainText) = SanitizeDescription(request.DescriptionHtml);
        var skills = NormalizeSkills(request.Skills);
        var platforms = request.Platforms.Distinct().ToList();
        var (expMin, expMax) = ParseExperienceRange(request.YearsOfExperience);

        job.PostingDate = request.PostingDate;
        job.Title = request.Title.Trim();
        job.Department = request.Department.Trim();
        job.Designation = request.Designation.Trim();
        job.Location = request.Location.Trim();
        job.YearsExperienceText = request.YearsOfExperience.Trim();
        job.ExpMin = expMin;
        job.ExpMax = expMax;
        job.Vacancies = request.Vacancies;
        job.SkillsJson = JsonSerializer.Serialize(skills);
        job.DescriptionHtml = cleanHtml;
        job.DescriptionText = plainText;
        job.PlatformsJson = JsonSerializer.Serialize(platforms.Select(p => p.ToString()));
        job.UpdatedAt = _clock.UtcNow;

        await _jobRepository.SaveChangesAsync(ct);
        await _auditLogger.LogAsync(actor, "JOB_UPDATED", "Job", job.JobCode, null, ip, ct);

        return ToDetailDto(job);
    }

    public async Task<JobDetailAdminDto> ConfirmJobAsync(
        long id,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var job = await RequireJobAsync(id, ct);
        var now = _clock.UtcNow;
        job.Confirm(now);

        var platforms = DeserializePlatforms(job.PlatformsJson);
        var posts = platforms.Select(platform => new JobPlatformPost
        {
            TenantId = job.TenantId,
            JobId = job.Id,
            Platform = platform,
            Status = platform == JobPlatform.CAREER_PAGE ? PlatformPostStatus.LIVE : PlatformPostStatus.READY_TO_POST,
            PostedAt = platform == JobPlatform.CAREER_PAGE ? now : null
        }).ToList();

        await _jobRepository.AddPlatformPostsAsync(posts, ct);
        await _jobRepository.SaveChangesAsync(ct);
        await _auditLogger.LogAsync(actor, "JOB_CONFIRMED", "Job", job.JobCode, null, ip, ct);

        if (_linkedInAutoPostService is not null && platforms.Contains(JobPlatform.LINKEDIN))
        {
            await _linkedInAutoPostService.TryAutoPostOnConfirmAsync(job.Id, actor, ip, ct);
        }

        return ToDetailDto(job);
    }

    public async Task<JobDetailAdminDto> CloseJobAsync(
        long id,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var job = await RequireJobAsync(id, ct);
        job.Close(_clock.UtcNow);

        await _jobRepository.SaveChangesAsync(ct);
        await _auditLogger.LogAsync(actor, "JOB_CLOSED", "Job", job.JobCode, null, ip, ct);

        return ToDetailDto(job);
    }

    private async Task<Tenant> RequireTenantAsync(CancellationToken ct) =>
        await _jobRepository.GetCurrentTenantAsync(ct)
        ?? throw new DomainException("TENANT_NOT_FOUND", "Tenant was not found.", 404);

    private async Task<Job> RequireJobAsync(long id, CancellationToken ct) =>
        await _jobRepository.GetByIdAsync(id, ct)
        ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

    private (string CleanHtml, string PlainText) SanitizeDescription(string rawHtml)
    {
        var clean = _sanitizer.Sanitize(rawHtml);
        var plain = _sanitizer.ToPlainText(clean);
        if (string.IsNullOrWhiteSpace(plain))
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Job description cannot be empty.",
                400,
                new Dictionary<string, string[]> { ["descriptionHtml"] = ["Job description is required."] });
        }

        return (clean, plain);
    }

    private static List<string> NormalizeSkills(IReadOnlyList<string> skills) =>
        skills.Select(s => s.Trim())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static (int? Min, int? Max) ParseExperienceRange(string text)
    {
        var matches = ExperienceDigitsRegex().Matches(text);
        if (matches.Count == 0)
        {
            return (null, null);
        }

        var first = int.Parse(matches[0].Value, CultureInfo.InvariantCulture);
        if (matches.Count >= 2)
        {
            var second = int.Parse(matches[1].Value, CultureInfo.InvariantCulture);
            return (Math.Min(first, second), Math.Max(first, second));
        }

        return text.Contains('+') ? (first, null) : (first, first);
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex ExperienceDigitsRegex();

    private static JobSummaryAdminDto ToSummaryDto(Job job) =>
        new(
            job.Id,
            job.JobCode,
            job.PostingDate,
            job.Title,
            job.Department,
            job.Designation,
            job.Location,
            job.YearsExperienceText,
            job.Vacancies,
            DeserializePlatforms(job.PlatformsJson),
            job.Status);

    private static JobDetailAdminDto ToDetailDto(Job job) =>
        new(
            job.Id,
            job.JobCode,
            job.PostingDate,
            job.Title,
            job.Department,
            job.Designation,
            job.Location,
            job.YearsExperienceText,
            job.Vacancies,
            DeserializeSkills(job.SkillsJson),
            job.DescriptionHtml,
            job.DescriptionText,
            DeserializePlatforms(job.PlatformsJson),
            job.Status,
            job.ConfirmedAt,
            job.ClosedAt,
            job.UpdatedAt);

    private static IReadOnlyList<string> DeserializeSkills(string json) =>
        JsonSerializer.Deserialize<List<string>>(json) ?? [];

    private static IReadOnlyList<JobPlatform> DeserializePlatforms(string json)
    {
        var names = JsonSerializer.Deserialize<List<string>>(json) ?? [];
        var list = new List<JobPlatform>();
        foreach (var name in names)
        {
            if (Enum.TryParse<JobPlatform>(name, ignoreCase: true, out var parsed))
            {
                list.Add(parsed);
            }
        }
        return list;
    }
}
