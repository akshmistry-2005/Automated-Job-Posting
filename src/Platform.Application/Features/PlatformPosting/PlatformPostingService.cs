using System.Text.Json;
using System.Text.Json.Serialization;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.LinkedIn;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.PlatformPosting;

public sealed class PlatformPostingService : IPlatformPostingService
{
    private readonly IPlatformPostingRepository _repository;
    private readonly IReadOnlyDictionary<JobPlatform, IPlatformAdapter> _adapters;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;
    private readonly ILinkedInTemplateService? _linkedInTemplateService;

    public PlatformPostingService(
        IPlatformPostingRepository repository,
        IEnumerable<IPlatformAdapter> adapters,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock,
        ILinkedInTemplateService? linkedInTemplateService = null)
    {
        _repository = repository;
        _adapters = adapters.ToDictionary(a => a.Platform);
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
        _linkedInTemplateService = linkedInTemplateService;
    }

    public async Task<JobPlatformPostsDto> GetJobPlatformPostsAsync(long jobId, CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

        if (job.Status == JobStatus.DRAFT)
        {
            throw new DomainException(
                "JOB_NOT_CONFIRMED",
                "Confirm and Post this draft job before opening Platform Posting.",
                409);
        }

        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting();
        var existingPosts = (await _repository.ListPlatformPostsAsync(jobId, ct)).ToList();
        var selectedPlatforms = DeserializePlatforms(job.PlatformsJson);

        var context = new PlatformPublishContext(job, settings);
        var missingPosts = new List<JobPlatformPost>();
        foreach (var platform in selectedPlatforms)
        {
            if (existingPosts.All(p => p.Platform != platform) && _adapters.TryGetValue(platform, out var adapter))
            {
                var published = await adapter.PublishAsync(context, ct);
                missingPosts.Add(new JobPlatformPost
                {
                    TenantId = tenantId,
                    JobId = job.Id,
                    Platform = platform,
                    Status = published.InitialStatus,
                    ExternalUrl = published.ExternalUrl,
                    PostedAt = published.InitialStatus == PlatformPostStatus.LIVE ? _clock.UtcNow : null
                });
            }
        }

        if (missingPosts.Count > 0)
        {
            await _repository.AddPlatformPostsAsync(missingPosts, ct);
            await _repository.SaveChangesAsync(ct);
            existingPosts.AddRange(missingPosts);
        }

        var items = new List<PlatformPostItemDto>(selectedPlatforms.Count);
        foreach (var platform in selectedPlatforms)
        {
            var post = existingPosts.FirstOrDefault(p => p.Platform == platform);
            var adapter = _adapters[platform];
            var preview = await adapter.UpdateAsync(context, ct);
            var status = post?.Status ?? await adapter.GetStatusAsync(job.Id, post, ct);
            var listingText = platform == JobPlatform.LINKEDIN && _linkedInTemplateService is not null
                ? await _linkedInTemplateService.RenderJobCaptionAsync(job.Id, ct)
                : preview.ListingText;

            items.Add(new PlatformPostItemDto(
                platform,
                LabelFor(platform),
                status,
                preview.ApplyUrl,
                listingText,
                post?.ExternalUrl,
                post?.PostedAt,
                post?.LastError));
        }

        return new JobPlatformPostsDto(job.Id, job.JobCode, job.Title, job.Status, items);
    }

    public async Task<PlatformPostItemDto> MarkAsPostedAsync(
        long jobId,
        JobPlatform platform,
        MarkPlatformPostedRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        _ = RequireTenantId();
        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

        if (job.Status == JobStatus.DRAFT)
        {
            throw new DomainException("JOB_NOT_CONFIRMED", "Draft jobs cannot be marked posted.", 409);
        }

        string? normalizedUrl = null;
        if (!string.IsNullOrWhiteSpace(request.ExternalUrl))
        {
            var candidate = request.ExternalUrl.Trim();
            if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new DomainException(
                    "VALIDATION_ERROR",
                    "External URL must start with http:// or https://.",
                    400,
                    new Dictionary<string, string[]> { ["externalUrl"] = ["Provide a valid http:// or https:// URL."] });
            }

            normalizedUrl = uri.ToString();
        }

        var post = await _repository.GetPlatformPostAsync(jobId, platform, ct)
            ?? throw new DomainException("PLATFORM_POST_NOT_FOUND", "Platform post record was not found.", 404);

        post.Status = platform == JobPlatform.CAREER_PAGE ? PlatformPostStatus.LIVE : PlatformPostStatus.POSTED;
        post.ExternalUrl = normalizedUrl;
        post.LastError = null;
        post.PostedAt = _clock.UtcNow;

        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "PLATFORM_MARKED_POSTED",
            "JobPlatformPost",
            $"{job.JobCode}:{platform}",
            new { externalUrl = normalizedUrl },
            ip,
            ct);

        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting();
        var preview = await _adapters[platform].UpdateAsync(new PlatformPublishContext(job, settings), ct);

        return new PlatformPostItemDto(
            platform,
            LabelFor(platform),
            post.Status,
            preview.ApplyUrl,
            preview.ListingText,
            post.ExternalUrl,
            post.PostedAt);
    }

    public Task<IReadOnlyList<AuditLogItemDto>> ListAuditLogsAsync(int take = 100, CancellationToken ct = default)
    {
        _ = RequireTenantId();
        var clamped = Math.Clamp(take, 1, 200);
        return _repository.ListRecentAuditLogsAsync(clamped, ct);
    }

    private long RequireTenantId() =>
        _tenantContext.TenantId
        ?? throw new DomainException("TENANT_NOT_FOUND", "Tenant was not found.", 404);

    private static string LabelFor(JobPlatform platform) => platform switch
    {
        JobPlatform.CAREER_PAGE => "Career Page",
        JobPlatform.LINKEDIN => "LinkedIn",
        JobPlatform.NAUKRI => "Naukri.com",
        _ => platform.ToString()
    };

    private static readonly JsonSerializerOptions EnumJsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static List<JobPlatform> DeserializePlatforms(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<JobPlatform>>(json, EnumJsonOptions) ?? [JobPlatform.CAREER_PAGE];
        }
        catch (JsonException)
        {
            return [JobPlatform.CAREER_PAGE];
        }
    }
}
