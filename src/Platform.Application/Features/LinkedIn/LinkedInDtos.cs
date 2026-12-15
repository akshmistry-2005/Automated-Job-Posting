using System.Text.Json.Serialization;
using Platform.Application.Features.Emails;
using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Application.Features.LinkedIn;

public sealed record LinkedInConnectionStatusDto(
    [property: JsonPropertyName("oauthConfigured")] bool OAuthConfigured,
    bool Connected,
    string? DisplayName,
    string? AccountEmail,
    DateTime? ConnectedAt,
    DateTime? AccessTokenExpiresAt);

public sealed record LinkedInConnectUrlDto(string AuthorizationUrl);

public sealed record LinkedInVisualConfigDto(
    string BackgroundStart,
    string BackgroundEnd,
    string AccentColor,
    string BadgeText,
    string FooterText,
    bool ShowDepartment,
    bool ShowSkills,
    bool UseCustomSvg);

public sealed record LinkedInPostTemplateDto(
    string Name,
    string CaptionTemplate,
    string ImageSvgTemplate,
    LinkedInVisualConfigDto VisualConfig,
    DateTime UpdatedAt);

public sealed record UpdateLinkedInTemplateRequest(
    string Name,
    string CaptionTemplate,
    string? ImageSvgTemplate,
    LinkedInVisualConfigDto VisualConfig);

public sealed record PreviewLinkedInTemplateRequest(
    string? Name,
    string? CaptionTemplate,
    string? ImageSvgTemplate,
    LinkedInVisualConfigDto? VisualConfig);

public sealed record PreviewLinkedInTemplateResultDto(
    string Caption,
    string ImageSvg,
    string ImageBase64Png);

public sealed record LinkedInPublishJobResultDto(
    PlatformPostStatus Status,
    string? ExternalUrl,
    string? LastError,
    DateTime? PostedAt);

public interface ILinkedInRepository
{
    Task<LinkedInConnection?> GetConnectionAsync(CancellationToken ct = default);
    Task<LinkedInConnection?> GetConnectionForTenantAsync(long tenantId, CancellationToken ct = default);
    Task UpsertConnectionAsync(LinkedInConnection connection, CancellationToken ct = default);
    Task DeleteConnectionAsync(LinkedInConnection connection, CancellationToken ct = default);

    Task<LinkedInPostTemplate?> GetTemplateAsync(CancellationToken ct = default);
    Task<LinkedInPostTemplate?> GetTemplateForTenantAsync(long tenantId, CancellationToken ct = default);
    Task UpsertTemplateAsync(LinkedInPostTemplate template, CancellationToken ct = default);

    Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default);
    Task<TenantSetting?> GetTenantSettingsForTenantAsync(long tenantId, CancellationToken ct = default);
    Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default);
    Task<JobPlatformPost?> GetLinkedInPlatformPostAsync(long jobId, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface ILinkedInConnectionService
{
    Task<LinkedInConnectionStatusDto> GetStatusAsync(CancellationToken ct = default);
    Task<LinkedInConnectUrlDto> CreateConnectUrlAsync(string actor, string? ip, CancellationToken ct = default);
    Task<LinkedInConnectionStatusDto> HandleCallbackAsync(string code, string state, CancellationToken ct = default);
    Task DisconnectAsync(string actor, string? ip, CancellationToken ct = default);
}

public interface ILinkedInTemplateService
{
    IReadOnlyList<PlaceholderInfoDto> GetPlaceholders();
    Task<LinkedInPostTemplateDto> GetTemplateAsync(CancellationToken ct = default);
    Task<LinkedInPostTemplateDto> UpdateTemplateAsync(UpdateLinkedInTemplateRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<PreviewLinkedInTemplateResultDto> PreviewWithSampleAsync(PreviewLinkedInTemplateRequest? draft, CancellationToken ct = default);
    Task<byte[]> RenderJobImagePngAsync(long jobId, CancellationToken ct = default);
    Task<string> RenderJobCaptionAsync(long jobId, CancellationToken ct = default);
}

public interface ILinkedInAutoPostService
{
    Task TryAutoPostOnConfirmAsync(long jobId, string actor, string? ip, CancellationToken ct = default);
    Task<LinkedInPublishJobResultDto> PublishJobNowAsync(long jobId, string actor, string? ip, CancellationToken ct = default);
}
