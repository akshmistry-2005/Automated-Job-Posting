using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.Setup;

public sealed class SetupService : ISetupService
{
    private const long MaxLogoBytes = 1024 * 1024;
    private const string LogoUrlPath = "/api/v1/admin/settings/logo";

    private readonly ISetupRepository _setupRepository;
    private readonly IFileStore _fileStore;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public SetupService(
        ISetupRepository setupRepository,
        IFileStore fileStore,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _setupRepository = setupRepository;
        _fileStore = fileStore;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public async Task<CompanyProfileDto> GetCompanyProfileAsync(CancellationToken ct = default)
    {
        var tenant = await RequireTenantAsync(ct);
        var settings = await RequireSettingsAsync(ct);
        return ToDto(tenant, settings);
    }

    public async Task<CompanyProfileDto> UpdateCompanyProfileAsync(
        UpdateCompanyProfileRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenant = await RequireTenantAsync(ct);
        var settings = await RequireSettingsAsync(ct);

        settings.CompanyName = request.CompanyName.Trim();
        settings.Address = request.Address.Trim();
        settings.ContactEmail = request.ContactEmail.Trim();
        settings.HrName = request.HrName.Trim();
        settings.HrEmail = request.HrEmail.Trim();
        settings.CareerSiteBaseUrl = request.CareerSiteBaseUrl.Trim().TrimEnd('/');
        tenant.Name = settings.CompanyName;
        tenant.JobIdPadWidth = request.JobIdPadWidth;

        await _setupRepository.SaveChangesAsync(ct);
        await _auditLogger.LogAsync(
            actor,
            "SETTINGS_COMPANY_UPDATED",
            "TenantSetting",
            settings.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            new { jobIdPadWidth = tenant.JobIdPadWidth },
            ip,
            ct);

        return ToDto(tenant, settings);
    }

    public async Task<CompanyProfileDto> UploadLogoAsync(
        string fileName,
        string contentType,
        Stream content,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("UNAUTHORIZED", "Tenant context is required.", 401);

        if (content.CanSeek)
        {
            if (content.Length == 0)
            {
                throw new DomainException("VALIDATION_ERROR", "Logo file cannot be empty.", 400);
            }

            if (content.Length > MaxLogoBytes)
            {
                throw new DomainException("FILE_TOO_LARGE", "Logo file exceeds the 1 MB limit.", 413);
            }
        }

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length == 0)
        {
            throw new DomainException("VALIDATION_ERROR", "Logo file cannot be empty.", 400);
        }

        if (buffer.Length > MaxLogoBytes)
        {
            throw new DomainException("FILE_TOO_LARGE", "Logo file exceeds the 1 MB limit.", 413);
        }

        var bytes = buffer.ToArray();
        var headerLength = Math.Min(bytes.Length, 16);
        if (!FileSignatureChecker.IsValidSignature(FilePurpose.LOGO, fileName, contentType, bytes.AsSpan(0, headerLength)))
        {
            throw new DomainException("UNSUPPORTED_FILE_TYPE", "Logo must be a valid PNG or JPEG image.", 415);
        }

        var tenant = await RequireTenantAsync(ct);
        var settings = await RequireSettingsAsync(ct);

        buffer.Position = 0;
        var stored = await _fileStore.SaveAsync(tenantId, FilePurpose.LOGO, buffer, ct);

        var fileRecord = new FileRecord
        {
            TenantId = tenantId,
            Purpose = FilePurpose.LOGO,
            StorageKey = stored.StorageKey,
            OriginalName = Path.GetFileName(fileName),
            MimeType = contentType.Trim().ToLowerInvariant(),
            SizeBytes = stored.SizeBytes,
            Sha256 = stored.Sha256,
            CreatedAt = _clock.UtcNow
        };
        await _setupRepository.AddFileRecordAsync(fileRecord, ct);
        await _setupRepository.SaveChangesAsync(ct);

        var oldLogoId = settings.LogoFileId;
        settings.LogoFileId = fileRecord.Id;
        await _setupRepository.SaveChangesAsync(ct);

        if (oldLogoId is long previousId)
        {
            var oldRecord = await _setupRepository.GetLogoFileAsync(previousId, ct);
            if (oldRecord is not null)
            {
                await _fileStore.DeleteAsync(oldRecord.StorageKey, ct);
                await _setupRepository.RemoveFileRecordAsync(oldRecord, ct);
                await _setupRepository.SaveChangesAsync(ct);
            }
        }

        await _auditLogger.LogAsync(
            actor,
            "SETTINGS_LOGO_UPDATED",
            "FileRecord",
            fileRecord.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            null,
            ip,
            ct);

        return ToDto(tenant, settings);
    }

    public async Task<LogoContentDto?> GetLogoAsync(CancellationToken ct = default)
    {
        var settings = await RequireSettingsAsync(ct);
        if (settings.LogoFileId is not long logoFileId)
        {
            return null;
        }

        var file = await _setupRepository.GetLogoFileAsync(logoFileId, ct);
        if (file is null)
        {
            return null;
        }

        var stream = await _fileStore.OpenReadAsync(file.StorageKey, ct);
        return stream is null ? null : new LogoContentDto(stream, file.MimeType, file.OriginalName);
    }

    public async Task<OriginsDto> GetOriginsAsync(CancellationToken ct = default)
    {
        var origins = await _setupRepository.GetCurrentOriginsAsync(ct);
        return new OriginsDto(origins);
    }

    public async Task<OriginsDto> UpdateOriginsAsync(
        UpdateOriginsRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var normalized = request.Origins
            .Select(o =>
            {
                var uri = new Uri(o.Trim());
                return uri.GetLeftPart(UriPartial.Authority).ToLowerInvariant();
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        await _setupRepository.ReplaceOriginsAsync(normalized, ct);
        await _setupRepository.SaveChangesAsync(ct);
        await _auditLogger.LogAsync(
            actor,
            "SETTINGS_ORIGINS_UPDATED",
            "TenantOrigin",
            (_tenantContext.TenantId ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture),
            new { count = normalized.Count },
            ip,
            ct);

        return new OriginsDto(normalized);
    }

    private async Task<Tenant> RequireTenantAsync(CancellationToken ct) =>
        await _setupRepository.GetCurrentTenantAsync(ct)
        ?? throw new DomainException("TENANT_NOT_FOUND", "Tenant was not found.", 404);

    private async Task<TenantSetting> RequireSettingsAsync(CancellationToken ct) =>
        await _setupRepository.GetCurrentSettingsAsync(ct)
        ?? throw new DomainException("SETTINGS_NOT_FOUND", "Tenant settings were not found.", 404);

    private static CompanyProfileDto ToDto(Tenant tenant, TenantSetting settings) =>
        new(
            settings.CompanyName,
            settings.Address,
            settings.ContactEmail,
            settings.HrName,
            settings.HrEmail,
            settings.CareerSiteBaseUrl,
            tenant.JobIdPadWidth,
            settings.LogoFileId.HasValue,
            settings.LogoFileId.HasValue ? LogoUrlPath : null);
}
