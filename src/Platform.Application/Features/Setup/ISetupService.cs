namespace Platform.Application.Features.Setup;

public interface ISetupService
{
    Task<CompanyProfileDto> GetCompanyProfileAsync(CancellationToken ct = default);
    Task<CompanyProfileDto> UpdateCompanyProfileAsync(UpdateCompanyProfileRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<CompanyProfileDto> UploadLogoAsync(string fileName, string contentType, Stream content, string actor, string? ip, CancellationToken ct = default);
    Task<LogoContentDto?> GetLogoAsync(CancellationToken ct = default);
    Task<OriginsDto> GetOriginsAsync(CancellationToken ct = default);
    Task<OriginsDto> UpdateOriginsAsync(UpdateOriginsRequest request, string actor, string? ip, CancellationToken ct = default);
}
