using Platform.Application.Common.Interfaces;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.LinkedIn;

public sealed class LinkedInAutoPostService : ILinkedInAutoPostService
{
    private readonly ILinkedInRepository _repository;
    private readonly ILinkedInTemplateService _templateService;
    private readonly ILinkedInOAuthClient _oauthClient;
    private readonly ILinkedInPostClient _postClient;
    private readonly ISecretEncryptionService _encryption;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public LinkedInAutoPostService(
        ILinkedInRepository repository,
        ILinkedInTemplateService templateService,
        ILinkedInOAuthClient oauthClient,
        ILinkedInPostClient postClient,
        ISecretEncryptionService encryption,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _repository = repository;
        _templateService = templateService;
        _oauthClient = oauthClient;
        _postClient = postClient;
        _encryption = encryption;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public async Task TryAutoPostOnConfirmAsync(long jobId, string actor, string? ip, CancellationToken ct = default)
    {
        var conn = await _repository.GetConnectionAsync(ct);
        if (conn is null)
        {
            return;
        }

        await PublishInternalAsync(jobId, conn, actor, ip, throwOnFailure: false, ct);
    }

    public async Task<LinkedInPublishJobResultDto> PublishJobNowAsync(
        long jobId,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var conn = await _repository.GetConnectionAsync(ct)
            ?? throw new DomainException(
                "LINKEDIN_NOT_CONNECTED",
                "Connect your LinkedIn account in Setup -> LinkedIn before auto-posting.",
                409);

        return await PublishInternalAsync(jobId, conn, actor, ip, throwOnFailure: true, ct);
    }

    private async Task<LinkedInPublishJobResultDto> PublishInternalAsync(
        long jobId,
        Domain.Entities.LinkedInConnection conn,
        string actor,
        string? ip,
        bool throwOnFailure,
        CancellationToken ct)
    {
        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

        if (job.Status == JobStatus.DRAFT)
        {
            throw new DomainException("JOB_NOT_CONFIRMED", "Confirm and Post this draft job before publishing to LinkedIn.", 409);
        }

        var post = await _repository.GetLinkedInPlatformPostAsync(jobId, ct)
            ?? throw new DomainException("PLATFORM_POST_NOT_FOUND", "LinkedIn platform post record was not found for this job.", 404);

        try
        {
            var accessToken = _encryption.Decrypt(conn.EncryptedAccessToken);
            if (conn.AccessTokenExpiresAt <= _clock.UtcNow.AddMinutes(5))
            {
                if (!string.IsNullOrWhiteSpace(conn.EncryptedRefreshToken))
                {
                    var refreshToken = _encryption.Decrypt(conn.EncryptedRefreshToken);
                    var refreshed = await _oauthClient.RefreshAccessTokenAsync(refreshToken, ct);
                    if (refreshed is not null)
                    {
                        accessToken = refreshed.AccessToken;
                        conn.EncryptedAccessToken = _encryption.Encrypt(refreshed.AccessToken);
                        if (!string.IsNullOrWhiteSpace(refreshed.RefreshToken))
                        {
                            conn.EncryptedRefreshToken = _encryption.Encrypt(refreshed.RefreshToken);
                        }

                        conn.AccessTokenExpiresAt = refreshed.AccessTokenExpiresAt;
                    }
                }
                else
                {
                    throw new DomainException(
                        "LINKEDIN_RECONNECT_REQUIRED",
                        "LinkedIn access token has expired. Reconnect your LinkedIn account in Setup -> LinkedIn.",
                        409);
                }
            }

            var caption = await _templateService.RenderJobCaptionAsync(jobId, ct);
            var pngBytes = await _templateService.RenderJobImagePngAsync(jobId, ct);
            var altText = $"{job.Title} ({job.JobCode}) — {job.Designation}, {job.YearsExperienceText}, {job.Location}";

            var result = await _postClient.PublishImagePostAsync(
                accessToken,
                conn.MemberId,
                caption,
                pngBytes,
                altText,
                ct);

            post.Status = PlatformPostStatus.POSTED;
            post.ExternalUrl = result.PostUrl;
            post.LastError = null;
            post.PostedAt = _clock.UtcNow;

            await _repository.SaveChangesAsync(ct);

            await _auditLogger.LogAsync(
                actor,
                "LINKEDIN_AUTO_POSTED",
                "JobPlatformPost",
                $"{job.JobCode}:LINKEDIN",
                new { result.PostUrn, result.PostUrl },
                ip,
                ct);

            return new LinkedInPublishJobResultDto(post.Status, post.ExternalUrl, post.LastError, post.PostedAt);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            post.Status = PlatformPostStatus.FAILED;
            post.LastError = ex.Message.Length > 1900 ? ex.Message[..1900] : ex.Message;
            await _repository.SaveChangesAsync(ct);

            await _auditLogger.LogAsync(
                actor,
                "LINKEDIN_AUTO_POST_FAILED",
                "JobPlatformPost",
                $"{job.JobCode}:LINKEDIN",
                new { error = post.LastError },
                ip,
                ct);

            if (throwOnFailure)
            {
                throw;
            }

            return new LinkedInPublishJobResultDto(post.Status, post.ExternalUrl, post.LastError, post.PostedAt);
        }
    }
}
