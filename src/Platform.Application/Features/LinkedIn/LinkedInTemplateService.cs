using System.Text.Json;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Emails;
using Platform.Application.Features.PlatformPosting;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.LinkedIn;

public sealed class LinkedInTemplateService : ILinkedInTemplateService
{
    private readonly ILinkedInRepository _repository;
    private readonly LinkedInTemplateRenderer _renderer;
    private readonly ISvgImageRenderer _imageRenderer;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public LinkedInTemplateService(
        ILinkedInRepository repository,
        LinkedInTemplateRenderer renderer,
        ISvgImageRenderer imageRenderer,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _repository = repository;
        _renderer = renderer;
        _imageRenderer = imageRenderer;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public IReadOnlyList<PlaceholderInfoDto> GetPlaceholders() => _renderer.GetAllowedPlaceholders();

    public async Task<LinkedInPostTemplateDto> GetTemplateAsync(CancellationToken ct = default)
    {
        var saved = await _repository.GetTemplateAsync(ct);
        if (saved is not null)
        {
            return ToDto(saved);
        }

        var defaultConfig = LinkedInTemplateRenderer.DefaultVisualConfig();
        return new LinkedInPostTemplateDto(
            "Default LinkedIn Job Post",
            LinkedInTemplateRenderer.DefaultCaptionTemplate(),
            LinkedInTemplateRenderer.BuildSvgFromVisualConfig(defaultConfig),
            defaultConfig,
            _clock.UtcNow);
    }

    public async Task<LinkedInPostTemplateDto> UpdateTemplateAsync(
        UpdateLinkedInTemplateRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("TENANT_NOT_FOUND", "Tenant was not found.", 404);

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new DomainException("VALIDATION_ERROR", "Template name is required.", 400);
        }

        if (string.IsNullOrWhiteSpace(request.CaptionTemplate))
        {
            throw new DomainException("VALIDATION_ERROR", "Caption template is required.", 400);
        }

        var svgTemplate = ResolveSvgTemplate(request.VisualConfig, request.ImageSvgTemplate);

        // Validate placeholders and ensure SVG renders cleanly before saving
        var unknownCaption = _renderer.FindUnknownTokens(request.CaptionTemplate);
        var unknownSvg = _renderer.FindUnknownTokens(svgTemplate);
        var allUnknown = unknownCaption.Concat(unknownSvg).Distinct(StringComparer.Ordinal).ToList();
        if (allUnknown.Count > 0)
        {
            throw new DomainException(
                "UNKNOWN_PLACEHOLDER",
                $"Unknown placeholder token(s): {string.Join(", ", allUnknown)}.",
                400);
        }

        var settings = await _repository.GetTenantSettingsAsync(ct);
        var sampleValues = LinkedInTemplateRenderer.BuildSampleValues(settings);
        var testSvg = _renderer.RenderSvg(svgTemplate, sampleValues);
        try
        {
            _ = _imageRenderer.RenderSvgToPng(testSvg);
        }
        catch (Exception ex)
        {
            throw new DomainException("INVALID_IMAGE_TEMPLATE", $"Image SVG template could not be rendered: {ex.Message}", 400);
        }

        var entity = await _repository.GetTemplateAsync(ct) ?? new LinkedInPostTemplate { TenantId = tenantId };
        entity.Name = request.Name.Trim();
        entity.CaptionTemplate = request.CaptionTemplate.Trim();
        entity.ImageSvgTemplate = svgTemplate;
        entity.VisualConfigJson = JsonSerializer.Serialize(request.VisualConfig);
        entity.UpdatedAt = _clock.UtcNow;

        await _repository.UpsertTemplateAsync(entity, ct);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "LINKEDIN_TEMPLATE_UPDATED",
            "LinkedInPostTemplate",
            tenantId.ToString(),
            new { entity.Name, request.VisualConfig.UseCustomSvg },
            ip,
            ct);

        return ToDto(entity);
    }

    public async Task<PreviewLinkedInTemplateResultDto> PreviewWithSampleAsync(
        PreviewLinkedInTemplateRequest? draft,
        CancellationToken ct = default)
    {
        var current = await GetTemplateAsync(ct);
        var captionTpl = draft is not null && !string.IsNullOrWhiteSpace(draft.CaptionTemplate)
            ? draft.CaptionTemplate
            : current.CaptionTemplate;
        var visualConfig = draft?.VisualConfig ?? current.VisualConfig;
        var svgTpl = draft?.VisualConfig is not null || !string.IsNullOrWhiteSpace(draft?.ImageSvgTemplate)
            ? ResolveSvgTemplate(visualConfig, draft?.ImageSvgTemplate ?? current.ImageSvgTemplate)
            : current.ImageSvgTemplate;

        var settings = await _repository.GetTenantSettingsAsync(ct);
        var sampleValues = LinkedInTemplateRenderer.BuildSampleValues(settings);

        var caption = _renderer.RenderCaption(captionTpl, sampleValues);
        var svg = _renderer.RenderSvg(svgTpl, sampleValues);
        byte[] pngBytes;
        try
        {
            pngBytes = _imageRenderer.RenderSvgToPng(svg);
        }
        catch (Exception ex)
        {
            throw new DomainException("INVALID_IMAGE_TEMPLATE", $"Image SVG template could not be rendered: {ex.Message}", 400);
        }

        return new PreviewLinkedInTemplateResultDto(caption, svg, Convert.ToBase64String(pngBytes));
    }

    public async Task<byte[]> RenderJobImagePngAsync(long jobId, CancellationToken ct = default)
    {
        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);
        var settings = await _repository.GetTenantSettingsAsync(ct);
        var tpl = await GetTemplateAsync(ct);

        var baseUrl = string.IsNullOrWhiteSpace(settings?.CareerSiteBaseUrl)
            ? "http://localhost:4000"
            : settings.CareerSiteBaseUrl.Trim();
        var applyUrl = ApplyLinkBuilder.BuildApplyUrl(baseUrl, job.JobCode, JobPlatform.LINKEDIN);
        var values = LinkedInTemplateRenderer.BuildPlaceholderValues(job, settings, applyUrl);

        var svg = _renderer.RenderSvg(tpl.ImageSvgTemplate, values);
        return _imageRenderer.RenderSvgToPng(svg);
    }

    public async Task<string> RenderJobCaptionAsync(long jobId, CancellationToken ct = default)
    {
        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);
        var settings = await _repository.GetTenantSettingsAsync(ct);
        var tpl = await GetTemplateAsync(ct);

        var baseUrl = string.IsNullOrWhiteSpace(settings?.CareerSiteBaseUrl)
            ? "http://localhost:4000"
            : settings.CareerSiteBaseUrl.Trim();
        var applyUrl = ApplyLinkBuilder.BuildApplyUrl(baseUrl, job.JobCode, JobPlatform.LINKEDIN);
        var values = LinkedInTemplateRenderer.BuildPlaceholderValues(job, settings, applyUrl);

        return _renderer.RenderCaption(tpl.CaptionTemplate, values);
    }

    private static string ResolveSvgTemplate(LinkedInVisualConfigDto visualConfig, string? rawSvg) =>
        visualConfig.UseCustomSvg && !string.IsNullOrWhiteSpace(rawSvg)
            ? rawSvg.Trim()
            : LinkedInTemplateRenderer.BuildSvgFromVisualConfig(visualConfig);

    private static LinkedInPostTemplateDto ToDto(LinkedInPostTemplate entity)
    {
        LinkedInVisualConfigDto visualConfig;
        try
        {
            visualConfig = JsonSerializer.Deserialize<LinkedInVisualConfigDto>(entity.VisualConfigJson)
                ?? LinkedInTemplateRenderer.DefaultVisualConfig();
        }
        catch (JsonException)
        {
            visualConfig = LinkedInTemplateRenderer.DefaultVisualConfig();
        }

        return new LinkedInPostTemplateDto(
            entity.Name,
            entity.CaptionTemplate,
            entity.ImageSvgTemplate,
            visualConfig,
            entity.UpdatedAt);
    }
}
