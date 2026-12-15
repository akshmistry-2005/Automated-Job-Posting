using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Application.Features.PlatformPosting;

public sealed class ManualPlatformAdapter : IPlatformAdapter
{
    public ManualPlatformAdapter(JobPlatform platform)
    {
        Platform = platform;
    }

    public JobPlatform Platform { get; }

    public Task<PlatformPublishResult> PublishAsync(PlatformPublishContext context, CancellationToken ct = default)
    {
        var applyUrl = ApplyLinkBuilder.BuildApplyUrl(context.Settings.CareerSiteBaseUrl, context.Job.JobCode, Platform);
        var listingText = ApplyLinkBuilder.BuildListingText(context.Job, context.Settings, Platform, applyUrl);
        var status = Platform == JobPlatform.CAREER_PAGE ? PlatformPostStatus.LIVE : PlatformPostStatus.READY_TO_POST;

        return Task.FromResult(new PlatformPublishResult(status, applyUrl, listingText, null));
    }

    public Task<PlatformPublishResult> UpdateAsync(PlatformPublishContext context, CancellationToken ct = default) =>
        PublishAsync(context, ct);

    public Task CloseAsync(long jobId, CancellationToken ct = default) =>
        Task.CompletedTask;

    public Task<PlatformPostStatus> GetStatusAsync(long jobId, JobPlatformPost? post, CancellationToken ct = default)
    {
        var defaultStatus = Platform == JobPlatform.CAREER_PAGE ? PlatformPostStatus.LIVE : PlatformPostStatus.READY_TO_POST;
        return Task.FromResult(post?.Status ?? defaultStatus);
    }
}
