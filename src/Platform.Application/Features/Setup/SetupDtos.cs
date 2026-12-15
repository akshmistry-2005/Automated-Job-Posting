using Platform.Domain.Entities;

namespace Platform.Application.Features.Setup;

public sealed record CompanyProfileDto(
    string CompanyName,
    string Address,
    string ContactEmail,
    string HrName,
    string HrEmail,
    string CareerSiteBaseUrl,
    int JobIdPadWidth,
    bool HasLogo,
    string? LogoUrl);

public sealed record UpdateCompanyProfileRequest(
    string CompanyName,
    string Address,
    string ContactEmail,
    string HrName,
    string HrEmail,
    string CareerSiteBaseUrl,
    int JobIdPadWidth);

public sealed record OriginsDto(IReadOnlyList<string> Origins);

public sealed record UpdateOriginsRequest(IReadOnlyList<string> Origins);

public sealed record LogoContentDto(Stream Content, string MimeType, string FileName);

public interface ISetupRepository
{
    Task<Tenant?> GetCurrentTenantAsync(CancellationToken ct = default);
    Task<TenantSetting?> GetCurrentSettingsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetCurrentOriginsAsync(CancellationToken ct = default);
    Task ReplaceOriginsAsync(IReadOnlyList<string> origins, CancellationToken ct = default);
    Task<FileRecord?> GetLogoFileAsync(long fileId, CancellationToken ct = default);
    Task AddFileRecordAsync(FileRecord file, CancellationToken ct = default);
    Task RemoveFileRecordAsync(FileRecord file, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
