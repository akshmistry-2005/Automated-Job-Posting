using Platform.Domain.Entities;

namespace Platform.Application.Features.Public;

public sealed record PublicApplyFileInput(string FileName, string ContentType, Stream Content);

public sealed record PublicApplyCommand(
    string JobCode,
    string? FullName,
    string? Email,
    decimal? TotalExperienceYears,
    string? Skills,
    string? ConsentAccepted,
    string? UtmSource,
    string? UtmMedium,
    string? UtmCampaign,
    string? WebsiteHoneypot,
    PublicApplyFileInput? Resume,
    PublicApplyFileInput? CoverLetter,
    string IpAddress);

public sealed record PublicApplyResultDto(string ApplicationReference, string Message);

public interface IPublicApplyService
{
    Task<PublicApplyResultDto> ApplyAsync(PublicApplyCommand command, CancellationToken ct = default);
}

public interface IApplicationRepository
{
    Task<bool> ExistsForJobAndEmailAsync(long jobId, string emailNormalized, CancellationToken ct = default);
    Task AddFileAsync(FileRecord file, CancellationToken ct = default);
    Task AddApplicationAsync(Domain.Entities.Application application, CancellationToken ct = default);
    Task AddStatusHistoryAsync(ApplicationStatusHistory history, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
