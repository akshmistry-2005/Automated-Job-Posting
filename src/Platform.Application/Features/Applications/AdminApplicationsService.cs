using System.Globalization;
using System.Text.Json;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Features.Applications;

public sealed class AdminApplicationsService : IAdminApplicationsService
{
    private readonly IAdminApplicationsRepository _repository;
    private readonly IFileStore _fileStore;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public AdminApplicationsService(
        IAdminApplicationsRepository repository,
        IFileStore fileStore,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _repository = repository;
        _fileStore = fileStore;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public async Task<IReadOnlyList<PostedJobCardDto>> ListPostedJobsAsync(CancellationToken ct = default)
    {
        var jobs = await _repository.ListNonDraftJobsAsync(ct);
        var counts = await _repository.GetApplicationCountsByJobAsync(ct);
        var countsByJobId = counts.ToDictionary(c => c.JobId);

        return jobs.Select(job =>
        {
            countsByJobId.TryGetValue(job.Id, out var c);
            return new PostedJobCardDto(
                job.Id,
                job.JobCode,
                job.Status,
                job.Title,
                job.DescriptionHtml,
                job.Location,
                DeserializePlatforms(job.PlatformsJson),
                job.PostingDate,
                job.Vacancies,
                c?.TotalCount ?? 0,
                c?.ShortlistedCount ?? 0);
        }).ToList();
    }

    public async Task<JobApplicationsListDto> ListJobApplicationsAsync(
        long jobId,
        string? source,
        CancellationToken ct = default)
    {
        var job = await _repository.GetNonDraftJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

        var normalizedSource = NormalizeSourceFilter(source);
        var apps = await _repository.ListApplicationsForJobAsync(job.Id, normalizedSource, ct);

        var items = apps.Select(a => new ApplicationRowDto(
            a.Id,
            a.ApplicationCode,
            a.FullName,
            a.Email,
            a.TotalExperienceYears,
            a.SkillsText,
            a.SourceLabel,
            DateTime.SpecifyKind(a.CreatedAt, DateTimeKind.Utc),
            a.Status)).ToList();

        return new JobApplicationsListDto(job.Id, job.JobCode, job.Title, job.Status, items);
    }

    public async Task<IReadOnlyList<ShortlistedCandidateDto>> ListShortlistedCandidatesAsync(
        long jobId,
        CancellationToken ct = default)
    {
        var job = await _repository.GetNonDraftJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

        var apps = await _repository.ListShortlistedForJobAsync(job.Id, ct);
        return apps.Select(a => new ShortlistedCandidateDto(
            a.Id,
            a.ApplicationCode,
            a.FullName,
            a.Email,
            a.TotalExperienceYears,
            a.SkillsText,
            a.Status)).ToList();
    }

    public async Task<CandidateDetailDto> GetCandidateDetailsAsync(long applicationId, CancellationToken ct = default)
    {
        var app = await _repository.GetApplicationByIdAsync(applicationId, ct)
            ?? throw new DomainException("APPLICATION_NOT_FOUND", "Candidate application was not found.", 404);

        return await BuildCandidateDetailAsync(app, ct);
    }

    public async Task<ApplicationFileDownloadDto> GetApplicationFileAsync(
        long applicationId,
        bool isCoverLetter,
        CancellationToken ct = default)
    {
        var app = await _repository.GetApplicationByIdAsync(applicationId, ct)
            ?? throw new DomainException("APPLICATION_NOT_FOUND", "Candidate application was not found.", 404);

        var fileId = isCoverLetter ? app.CoverLetterFileId : app.ResumeFileId;
        var file = await _repository.GetFileByIdAsync(fileId, ct)
            ?? throw new DomainException("FILE_NOT_FOUND", "Application document was not found.", 404);

        var stream = await _fileStore.OpenReadAsync(file.StorageKey, ct)
            ?? throw new DomainException("FILE_NOT_FOUND", "Stored document file was not found.", 404);

        return new ApplicationFileDownloadDto(stream, file.MimeType, file.OriginalName);
    }

    public async Task<CandidateDetailDto> ShortlistAsync(
        long applicationId,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var app = await _repository.GetApplicationByIdAsync(applicationId, ct)
            ?? throw new DomainException("APPLICATION_NOT_FOUND", "Candidate application was not found.", 404);

        var fromStatus = app.Shortlist();
        var now = _clock.UtcNow;

        await _repository.AddStatusHistoryAsync(new ApplicationStatusHistory
        {
            TenantId = app.TenantId,
            ApplicationId = app.Id,
            FromStatus = fromStatus,
            ToStatus = app.Status,
            Note = null,
            ChangedBy = actor,
            ChangedAt = now
        }, ct);

        await _repository.SaveChangesAsync(ct);
        await _auditLogger.LogAsync(
            actor,
            "APPLICATION_SHORTLISTED",
            "Application",
            app.ApplicationCode,
            new { fromStatus = fromStatus.ToString(), toStatus = app.Status.ToString() },
            ip,
            ct);

        return await BuildCandidateDetailAsync(app, ct);
    }

    public async Task<CandidateDetailDto> RejectAsync(
        long applicationId,
        string? note,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var app = await _repository.GetApplicationByIdAsync(applicationId, ct)
            ?? throw new DomainException("APPLICATION_NOT_FOUND", "Candidate application was not found.", 404);

        var fromStatus = app.Reject();
        var now = _clock.UtcNow;
        var cleanNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        await _repository.AddStatusHistoryAsync(new ApplicationStatusHistory
        {
            TenantId = app.TenantId,
            ApplicationId = app.Id,
            FromStatus = fromStatus,
            ToStatus = app.Status,
            Note = cleanNote,
            ChangedBy = actor,
            ChangedAt = now
        }, ct);

        await _repository.SaveChangesAsync(ct);
        await _auditLogger.LogAsync(
            actor,
            "APPLICATION_REJECTED",
            "Application",
            app.ApplicationCode,
            new { fromStatus = fromStatus.ToString(), toStatus = app.Status.ToString() },
            ip,
            ct);

        return await BuildCandidateDetailAsync(app, ct);
    }

    public async Task DeleteApplicationAsync(
        long applicationId,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var app = await _repository.GetApplicationByIdAsync(applicationId, ct)
            ?? throw new DomainException("APPLICATION_NOT_FOUND", "Candidate application was not found.", 404);

        var files = new List<FileRecord>();
        var resume = await _repository.GetFileByIdAsync(app.ResumeFileId, ct);
        if (resume is not null) files.Add(resume);

        var cover = await _repository.GetFileByIdAsync(app.CoverLetterFileId, ct);
        if (cover is not null) files.Add(cover);

        foreach (var file in files)
        {
            await _fileStore.DeleteAsync(file.StorageKey, ct);
        }

        var code = app.ApplicationCode;
        await _repository.DeleteApplicationCascadeAsync(app, files, ct);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "APPLICATION_DELETED",
            "Application",
            code,
            new { applicationId = applicationId.ToString(CultureInfo.InvariantCulture) },
            ip,
            ct);
    }

    private async Task<CandidateDetailDto> BuildCandidateDetailAsync(DomainApplication app, CancellationToken ct)
    {
        var job = await _repository.GetNonDraftJobByIdAsync(app.JobId, ct);
        var resume = await _repository.GetFileByIdAsync(app.ResumeFileId, ct);
        var cover = await _repository.GetFileByIdAsync(app.CoverLetterFileId, ct);
        var history = await _repository.ListStatusHistoryAsync(app.Id, ct);

        return new CandidateDetailDto(
            app.Id,
            app.JobId,
            job?.JobCode ?? string.Empty,
            job?.Title ?? string.Empty,
            app.ApplicationCode,
            app.FullName,
            app.Email,
            app.TotalExperienceYears,
            app.SkillsText,
            app.SourceLabel,
            app.UtmSource,
            app.UtmMedium,
            app.UtmCampaign,
            DateTime.SpecifyKind(app.ConsentAcceptedAt, DateTimeKind.Utc),
            DateTime.SpecifyKind(app.CreatedAt, DateTimeKind.Utc),
            app.Status,
            resume?.OriginalName ?? "resume.pdf",
            cover?.OriginalName ?? "cover-letter.pdf",
            history.Select(h => new StatusHistoryItemDto(
                h.FromStatus,
                h.ToStatus,
                h.Note,
                h.ChangedBy,
                DateTime.SpecifyKind(h.ChangedAt, DateTimeKind.Utc))).ToList());
    }

    private static string? NormalizeSourceFilter(string? source)
    {
        if (string.IsNullOrWhiteSpace(source) || source.Trim().Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var trimmed = source.Trim();
        if (trimmed.Equals("linkedin", StringComparison.OrdinalIgnoreCase)) return "LinkedIn";
        if (trimmed.Equals("naukri", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("naukri.com", StringComparison.OrdinalIgnoreCase)) return "Naukri.com";
        if (trimmed.Equals("career website", StringComparison.OrdinalIgnoreCase)) return "Career Website";
        return trimmed;
    }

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
