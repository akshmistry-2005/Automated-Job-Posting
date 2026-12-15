using Platform.Domain.Entities;

namespace Platform.Application.Features.Public;

public sealed record PublicJobSummaryDto(
    string JobId,
    string Title,
    string Designation,
    string Department,
    string Location,
    string YearsOfExperience,
    int Vacancies,
    DateOnly PostedDate,
    IReadOnlyList<string> Skills,
    string Summary);

public sealed record PublicJobFiltersDto(
    IReadOnlyList<string> Departments,
    IReadOnlyList<string> Locations);

public sealed record PublicJobListResponseDto(
    IReadOnlyList<PublicJobSummaryDto> Items,
    int Page,
    int PageSize,
    int Total,
    int TotalPages,
    PublicJobFiltersDto Filters);

public sealed record PublicJobDetailDto(
    string JobId,
    string Title,
    string Designation,
    string Department,
    string Location,
    string YearsOfExperience,
    int Vacancies,
    DateOnly PostedDate,
    IReadOnlyList<string> Skills,
    string Summary,
    string DescriptionHtml,
    string State,
    DateTime UpdatedAt);

public sealed record PublicSitemapJobDto(string JobId, DateTime UpdatedAt);

public sealed record PublicSitemapResponseDto(IReadOnlyList<PublicSitemapJobDto> Jobs);

public sealed record PublicJobsQuery(string? Q, string? Department, string? Location, int Page = 1, int PageSize = 10);

public interface IPublicJobsService
{
    Task<PublicJobListResponseDto> ListJobsAsync(PublicJobsQuery query, CancellationToken ct = default);
    Task<PublicJobDetailDto> GetJobDetailAsync(string jobCode, CancellationToken ct = default);
    Task<PublicSitemapResponseDto> GetSitemapDataAsync(CancellationToken ct = default);
}

public interface IPublicJobsRepository
{
    Task<IReadOnlyList<Job>> ListNonDraftJobsAsync(CancellationToken ct = default);
    Task<Job?> FindNonDraftByCodeAsync(string jobCode, CancellationToken ct = default);
}
