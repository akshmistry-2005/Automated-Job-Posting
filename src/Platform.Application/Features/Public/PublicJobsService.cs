using System.Text.Json;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.Public;

public sealed class PublicJobsService : IPublicJobsService
{
    private readonly IPublicJobsRepository _repository;

    public PublicJobsService(IPublicJobsRepository repository)
    {
        _repository = repository;
    }

    public async Task<PublicJobListResponseDto> ListJobsAsync(PublicJobsQuery query, CancellationToken ct = default)
    {
        var nonDrafts = await _repository.ListNonDraftJobsAsync(ct);
        var openCareerJobs = nonDrafts
            .Where(j => j.Status == JobStatus.OPEN && HasCareerPage(j))
            .OrderByDescending(j => j.PostingDate)
            .ThenByDescending(j => j.Id)
            .ToList();

        var departments = openCareerJobs
            .Select(j => j.Department)
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var locations = openCareerJobs
            .Select(j => j.Location)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(l => l, StringComparer.OrdinalIgnoreCase)
            .ToList();

        IEnumerable<Job> filtered = openCareerJobs;

        if (!string.IsNullOrWhiteSpace(query.Department))
        {
            var dept = query.Department.Trim();
            filtered = filtered.Where(j => j.Department.Equals(dept, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query.Location))
        {
            var loc = query.Location.Trim();
            filtered = filtered.Where(j => j.Location.Equals(loc, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var needle = query.Q.Trim();
            filtered = filtered.Where(j =>
                j.JobCode.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                j.Title.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                j.Designation.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                j.Department.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                j.Location.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                j.DescriptionText.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                j.SkillsJson.Contains(needle, StringComparison.OrdinalIgnoreCase));
        }

        var matched = filtered.ToList();
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);
        var total = matched.Count;
        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);

        var items = matched
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToSummary)
            .ToList();

        return new PublicJobListResponseDto(
            items,
            page,
            pageSize,
            total,
            totalPages,
            new PublicJobFiltersDto(departments, locations));
    }

    public async Task<PublicJobDetailDto> GetJobDetailAsync(string jobCode, CancellationToken ct = default)
    {
        var normalizedCode = jobCode.Trim().ToUpperInvariant();
        var job = await _repository.FindNonDraftByCodeAsync(normalizedCode, ct);
        if (job is null || job.Status == JobStatus.DRAFT || !HasCareerPage(job))
        {
            throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);
        }

        return new PublicJobDetailDto(
            job.JobCode,
            job.Title,
            job.Designation,
            job.Department,
            job.Location,
            job.YearsExperienceText,
            job.Vacancies,
            job.PostingDate,
            DeserializeSkills(job.SkillsJson),
            BuildSummary(job.DescriptionText),
            job.DescriptionHtml,
            job.Status.ToString(),
            DateTime.SpecifyKind(job.UpdatedAt, DateTimeKind.Utc));
    }

    public async Task<PublicSitemapResponseDto> GetSitemapDataAsync(CancellationToken ct = default)
    {
        var nonDrafts = await _repository.ListNonDraftJobsAsync(ct);
        var openCareerJobs = nonDrafts
            .Where(j => j.Status == JobStatus.OPEN && HasCareerPage(j))
            .OrderByDescending(j => j.UpdatedAt)
            .Select(j => new PublicSitemapJobDto(j.JobCode, DateTime.SpecifyKind(j.UpdatedAt, DateTimeKind.Utc)))
            .ToList();

        return new PublicSitemapResponseDto(openCareerJobs);
    }

    private static PublicJobSummaryDto ToSummary(Job job) =>
        new(
            job.JobCode,
            job.Title,
            job.Designation,
            job.Department,
            job.Location,
            job.YearsExperienceText,
            job.Vacancies,
            job.PostingDate,
            DeserializeSkills(job.SkillsJson),
            BuildSummary(job.DescriptionText));

    private static string BuildSummary(string plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText))
        {
            return string.Empty;
        }

        var trimmed = plainText.Trim();
        return trimmed.Length <= 200 ? trimmed : $"{trimmed[..197]}...";
    }

    private static bool HasCareerPage(Job job)
    {
        var platforms = JsonSerializer.Deserialize<List<string>>(job.PlatformsJson) ?? [];
        return platforms.Any(p => p.Equals(nameof(JobPlatform.CAREER_PAGE), StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<string> DeserializeSkills(string json) =>
        JsonSerializer.Deserialize<List<string>>(json) ?? [];
}
