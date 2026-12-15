using Platform.Domain.Entities;
using Platform.Domain.Enums;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Features.Applications;

public sealed record PostedJobCardDto(
    long Id,
    string JobCode,
    JobStatus Status,
    string Title,
    string DescriptionHtml,
    string Location,
    IReadOnlyList<JobPlatform> Platforms,
    DateOnly PostingDate,
    int Vacancies,
    int TotalApplications,
    int ShortlistedCount);

public sealed record ApplicationRowDto(
    long Id,
    string ApplicationCode,
    string FullName,
    string Email,
    decimal TotalExperienceYears,
    string Skills,
    string SourceLabel,
    DateTime CreatedAt,
    ApplicationStatus Status);

public sealed record JobApplicationsListDto(
    long JobId,
    string JobCode,
    string JobTitle,
    JobStatus JobStatus,
    IReadOnlyList<ApplicationRowDto> Items);

public sealed record StatusHistoryItemDto(
    ApplicationStatus? FromStatus,
    ApplicationStatus ToStatus,
    string? Note,
    string ChangedBy,
    DateTime ChangedAt);

public sealed record CandidateDetailDto(
    long Id,
    long JobId,
    string JobCode,
    string JobTitle,
    string ApplicationCode,
    string FullName,
    string Email,
    decimal TotalExperienceYears,
    string Skills,
    string SourceLabel,
    string? UtmSource,
    string? UtmMedium,
    string? UtmCampaign,
    DateTime ConsentAcceptedAt,
    DateTime CreatedAt,
    ApplicationStatus Status,
    string ResumeFileName,
    string CoverLetterFileName,
    IReadOnlyList<StatusHistoryItemDto> History);

public sealed record ShortlistedCandidateDto(
    long Id,
    string ApplicationCode,
    string FullName,
    string Email,
    decimal TotalExperienceYears,
    string Skills,
    ApplicationStatus Status);

public sealed record RejectApplicationRequest(string? Note);

public sealed record ApplicationFileDownloadDto(Stream Content, string MimeType, string FileName);

public sealed record JobApplicationCounts(long JobId, int TotalCount, int ShortlistedCount);

public interface IAdminApplicationsRepository
{
    Task<IReadOnlyList<Job>> ListNonDraftJobsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<JobApplicationCounts>> GetApplicationCountsByJobAsync(CancellationToken ct = default);
    Task<Job?> GetNonDraftJobByIdAsync(long jobId, CancellationToken ct = default);
    Task<IReadOnlyList<DomainApplication>> ListApplicationsForJobAsync(long jobId, string? sourceLabel, CancellationToken ct = default);
    Task<IReadOnlyList<DomainApplication>> ListShortlistedForJobAsync(long jobId, CancellationToken ct = default);
    Task<DomainApplication?> GetApplicationByIdAsync(long applicationId, CancellationToken ct = default);
    Task<IReadOnlyList<ApplicationStatusHistory>> ListStatusHistoryAsync(long applicationId, CancellationToken ct = default);
    Task<FileRecord?> GetFileByIdAsync(long fileId, CancellationToken ct = default);
    Task AddStatusHistoryAsync(ApplicationStatusHistory history, CancellationToken ct = default);
    Task DeleteApplicationCascadeAsync(DomainApplication application, IReadOnlyList<FileRecord> files, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IAdminApplicationsService
{
    Task<IReadOnlyList<PostedJobCardDto>> ListPostedJobsAsync(CancellationToken ct = default);
    Task<JobApplicationsListDto> ListJobApplicationsAsync(long jobId, string? source, CancellationToken ct = default);
    Task<IReadOnlyList<ShortlistedCandidateDto>> ListShortlistedCandidatesAsync(long jobId, CancellationToken ct = default);
    Task<CandidateDetailDto> GetCandidateDetailsAsync(long applicationId, CancellationToken ct = default);
    Task<ApplicationFileDownloadDto> GetApplicationFileAsync(long applicationId, bool isCoverLetter, CancellationToken ct = default);
    Task<CandidateDetailDto> ShortlistAsync(long applicationId, string actor, string? ip, CancellationToken ct = default);
    Task<CandidateDetailDto> RejectAsync(long applicationId, string? note, string actor, string? ip, CancellationToken ct = default);
    Task DeleteApplicationAsync(long applicationId, string actor, string? ip, CancellationToken ct = default);
}
