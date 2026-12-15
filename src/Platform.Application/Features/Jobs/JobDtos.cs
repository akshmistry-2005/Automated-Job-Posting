using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Application.Features.Jobs;

public sealed record NextJobIdDto(string JobCode);

public sealed record CreateOrUpdateJobRequest(
    DateOnly PostingDate,
    string Title,
    string Department,
    string Designation,
    string Location,
    string YearsOfExperience,
    int Vacancies,
    IReadOnlyList<string> Skills,
    string DescriptionHtml,
    IReadOnlyList<JobPlatform> Platforms);

public sealed record JobSummaryAdminDto(
    long Id,
    string JobCode,
    DateOnly PostingDate,
    string Title,
    string Department,
    string Designation,
    string Location,
    string YearsOfExperience,
    int Vacancies,
    IReadOnlyList<JobPlatform> Platforms,
    JobStatus Status);

public sealed record JobDetailAdminDto(
    long Id,
    string JobCode,
    DateOnly PostingDate,
    string Title,
    string Department,
    string Designation,
    string Location,
    string YearsOfExperience,
    int Vacancies,
    IReadOnlyList<string> Skills,
    string DescriptionHtml,
    string DescriptionText,
    IReadOnlyList<JobPlatform> Platforms,
    JobStatus Status,
    DateTime? ConfirmedAt,
    DateTime? ClosedAt,
    DateTime UpdatedAt);

public interface IJobRepository
{
    Task<Tenant?> GetCurrentTenantAsync(CancellationToken ct = default);
    Task<long> PeekCurrentCounterAsync(string counterKey, CancellationToken ct = default);
    Task<IReadOnlyList<Job>> ListAdminJobsAsync(CancellationToken ct = default);
    Task<Job?> GetByIdAsync(long id, CancellationToken ct = default);
    Task AddJobAsync(Job job, CancellationToken ct = default);
    Task AddPlatformPostsAsync(IEnumerable<JobPlatformPost> posts, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IJobService
{
    Task<NextJobIdDto> GetNextJobIdAsync(CancellationToken ct = default);
    Task<IReadOnlyList<JobSummaryAdminDto>> ListJobsAsync(CancellationToken ct = default);
    Task<JobDetailAdminDto> GetJobAsync(long id, CancellationToken ct = default);
    Task<JobDetailAdminDto> CreateDraftAsync(CreateOrUpdateJobRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<JobDetailAdminDto> UpdateJobAsync(long id, CreateOrUpdateJobRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<JobDetailAdminDto> ConfirmJobAsync(long id, string actor, string? ip, CancellationToken ct = default);
    Task<JobDetailAdminDto> CloseJobAsync(long id, string actor, string? ip, CancellationToken ct = default);
}
