using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.LinkedIn;
using Platform.Application.Features.PlatformPosting;
using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Application.Tests.LinkedIn;

public sealed class LinkedInFeatureTests
{
    [Fact]
    [Trait("Level", "Unit")]
    public void Should_RenderCaptionAndSvgWithJobFieldsAndSrcLinkedIn_When_UsingTemplateRenderer()
    {
        var renderer = new LinkedInTemplateRenderer();
        var job = new Job
        {
            Id = 5,
            JobCode = "JOB0005",
            Title = "Backend Engineer",
            Designation = "Senior Software Engineer",
            Department = "Platform",
            Location = "Vadodara",
            YearsExperienceText = "4-6 years",
            Vacancies = 2,
            SkillsJson = "[\".NET\", \"MySQL\"]"
        };
        var settings = new TenantSetting
        {
            CompanyName = "Pravion Technologies",
            CareerSiteBaseUrl = "http://localhost:4000"
        };

        var applyUrl = ApplyLinkBuilder.BuildApplyUrl(settings.CareerSiteBaseUrl, job.JobCode, JobPlatform.LINKEDIN);
        applyUrl.Should().Contain("src=linkedin");

        var values = LinkedInTemplateRenderer.BuildPlaceholderValues(job, settings, applyUrl);
        var caption = renderer.RenderCaption(LinkedInTemplateRenderer.DefaultCaptionTemplate(), values);
        var svg = renderer.RenderSvg(
            LinkedInTemplateRenderer.BuildSvgFromVisualConfig(LinkedInTemplateRenderer.DefaultVisualConfig()),
            values);

        caption.Should().Contain("JOB0005");
        caption.Should().Contain("Senior Software Engineer");
        caption.Should().Contain("4-6 years");
        caption.Should().Contain("Vadodara");
        caption.Should().Contain("src=linkedin");

        svg.Should().Contain("JOB0005");
        svg.Should().Contain("Senior Software Engineer");
        svg.Should().Contain("4-6 years");
        svg.Should().Contain("Vadodara");
    }

    [Fact]
    [Trait("Level", "Unit")]
    public async Task Should_AutoPostOnConfirmAndMarkPosted_When_LinkedInConnected()
    {
        var repo = Substitute.For<ILinkedInRepository>();
        var tplService = Substitute.For<ILinkedInTemplateService>();
        var oauthClient = Substitute.For<ILinkedInOAuthClient>();
        var postClient = Substitute.For<ILinkedInPostClient>();
        var encryption = Substitute.For<ISecretEncryptionService>();
        var audit = Substitute.For<IAuditLogger>();
        var clock = Substitute.For<IClock>();

        var now = new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
        clock.UtcNow.Returns(now);

        var conn = new LinkedInConnection
        {
            Id = 1,
            TenantId = 1,
            MemberId = "member-123",
            DisplayName = "Aksh Mistry",
            EncryptedAccessToken = "enc-token",
            AccessTokenExpiresAt = now.AddDays(30)
        };
        var job = new Job
        {
            Id = 12,
            TenantId = 1,
            JobCode = "JOB0012",
            Title = "Full Stack Engineer",
            Designation = "Software Engineer",
            Location = "Vadodara",
            YearsExperienceText = "2-4 years",
            Status = JobStatus.OPEN
        };
        var post = new JobPlatformPost
        {
            Id = 9,
            TenantId = 1,
            JobId = 12,
            Platform = JobPlatform.LINKEDIN,
            Status = PlatformPostStatus.READY_TO_POST
        };

        repo.GetConnectionAsync(Arg.Any<CancellationToken>()).Returns(conn);
        repo.GetJobByIdAsync(12, Arg.Any<CancellationToken>()).Returns(job);
        repo.GetLinkedInPlatformPostAsync(12, Arg.Any<CancellationToken>()).Returns(post);
        encryption.Decrypt("enc-token").Returns("plain-token");
        tplService.RenderJobCaptionAsync(12, Arg.Any<CancellationToken>()).Returns("Hiring! http://localhost:4000/careers/JOB0012?src=linkedin");
        tplService.RenderJobImagePngAsync(12, Arg.Any<CancellationToken>()).Returns([0x89, 0x50, 0x4E, 0x47]);
        postClient.PublishImagePostAsync(
                "plain-token",
                "member-123",
                Arg.Is<string>(c => c.Contains("src=linkedin")),
                Arg.Any<byte[]>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(new LinkedInPostPublishResult("urn:li:share:999", "https://www.linkedin.com/feed/update/urn:li:share:999"));

        var sut = new LinkedInAutoPostService(repo, tplService, oauthClient, postClient, encryption, audit, clock);
        await sut.TryAutoPostOnConfirmAsync(12, "1", "127.0.0.1");

        post.Status.Should().Be(PlatformPostStatus.POSTED);
        post.ExternalUrl.Should().Be("https://www.linkedin.com/feed/update/urn:li:share:999");
        post.LastError.Should().BeNull();
        post.PostedAt.Should().Be(now);
    }

    [Fact]
    [Trait("Level", "Unit")]
    public async Task Should_MarkFailedWithoutThrowing_When_AutoPostFailsOnConfirm()
    {
        var repo = Substitute.For<ILinkedInRepository>();
        var tplService = Substitute.For<ILinkedInTemplateService>();
        var oauthClient = Substitute.For<ILinkedInOAuthClient>();
        var postClient = Substitute.For<ILinkedInPostClient>();
        var encryption = Substitute.For<ISecretEncryptionService>();
        var audit = Substitute.For<IAuditLogger>();
        var clock = Substitute.For<IClock>();

        var now = new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
        clock.UtcNow.Returns(now);

        var conn = new LinkedInConnection
        {
            Id = 1,
            TenantId = 1,
            MemberId = "member-123",
            DisplayName = "Aksh Mistry",
            EncryptedAccessToken = "enc-token",
            AccessTokenExpiresAt = now.AddDays(30)
        };
        var job = new Job { Id = 12, TenantId = 1, JobCode = "JOB0012", Status = JobStatus.OPEN };
        var post = new JobPlatformPost { Id = 9, TenantId = 1, JobId = 12, Platform = JobPlatform.LINKEDIN, Status = PlatformPostStatus.READY_TO_POST };

        repo.GetConnectionAsync(Arg.Any<CancellationToken>()).Returns(conn);
        repo.GetJobByIdAsync(12, Arg.Any<CancellationToken>()).Returns(job);
        repo.GetLinkedInPlatformPostAsync(12, Arg.Any<CancellationToken>()).Returns(post);
        encryption.Decrypt("enc-token").Returns("plain-token");
        tplService.RenderJobCaptionAsync(12, Arg.Any<CancellationToken>()).Returns("Caption");
        tplService.RenderJobImagePngAsync(12, Arg.Any<CancellationToken>()).Returns([1, 2, 3]);
        postClient.PublishImagePostAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<byte[]>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<LinkedInPostPublishResult>(_ => throw new InvalidOperationException("LinkedIn rate limit"));

        var sut = new LinkedInAutoPostService(repo, tplService, oauthClient, postClient, encryption, audit, clock);
        await sut.TryAutoPostOnConfirmAsync(12, "1", "127.0.0.1");

        post.Status.Should().Be(PlatformPostStatus.FAILED);
        post.LastError.Should().Contain("LinkedIn rate limit");
    }
}
