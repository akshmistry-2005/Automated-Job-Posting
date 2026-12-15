using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.PlatformPosting;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Tests.PlatformPosting;

public sealed class PlatformPostingServiceTests
{
    private readonly IPlatformPostingRepository _repo = Substitute.For<IPlatformPostingRepository>();
    private readonly ITenantContext _tenant = Substitute.For<ITenantContext>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    public PlatformPostingServiceTests()
    {
        _tenant.TenantId.Returns(1L);
        _clock.UtcNow.Returns(new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc));
    }

    private PlatformPostingService CreateSut() =>
        new(
            _repo,
            [
                new ManualPlatformAdapter(JobPlatform.CAREER_PAGE),
                new ManualPlatformAdapter(JobPlatform.LINKEDIN),
                new ManualPlatformAdapter(JobPlatform.NAUKRI)
            ],
            _tenant,
            _audit,
            _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-PLT-02")]
    [Trait("TestId", "TC-PLT-03")]
    [Trait("Requirement", "FR-PLT-01")]
    [Trait("Requirement", "FR-PLT-03")]
    public async Task Should_ReturnPreviewsAndMarkPlatformPostedWithExternalUrl_When_Managed()
    {
        var job = new Job
        {
            Id = 7,
            TenantId = 1,
            JobCode = "JOB0007",
            Title = "Senior .NET Developer",
            Department = "Eng",
            Designation = "Mgr",
            Location = "Ahmedabad",
            YearsExperienceText = "5-8 years",
            Vacancies = 2,
            SkillsJson = "[\".NET\"]",
            DescriptionText = "Build APIs",
            PlatformsJson = "[\"CAREER_PAGE\",\"LINKEDIN\",\"NAUKRI\"]",
            Status = JobStatus.OPEN
        };
        var posts = new List<JobPlatformPost>
        {
            new() { Id = 1, TenantId = 1, JobId = 7, Platform = JobPlatform.CAREER_PAGE, Status = PlatformPostStatus.LIVE },
            new() { Id = 2, TenantId = 1, JobId = 7, Platform = JobPlatform.LINKEDIN, Status = PlatformPostStatus.READY_TO_POST },
            new() { Id = 3, TenantId = 1, JobId = 7, Platform = JobPlatform.NAUKRI, Status = PlatformPostStatus.READY_TO_POST }
        };

        _repo.GetJobByIdAsync(7, Arg.Any<CancellationToken>()).Returns(job);
        _repo.GetTenantSettingsAsync(Arg.Any<CancellationToken>()).Returns(new TenantSetting
        {
            CompanyName = "Pravion",
            CareerSiteBaseUrl = "http://localhost:4000"
        });
        _repo.ListPlatformPostsAsync(7, Arg.Any<CancellationToken>()).Returns(posts);
        _repo.GetPlatformPostAsync(7, JobPlatform.LINKEDIN, Arg.Any<CancellationToken>()).Returns(posts[1]);

        var sut = CreateSut();

        var view = await sut.GetJobPlatformPostsAsync(7);
        view.Platforms.Should().HaveCount(3);
        view.Platforms.First(p => p.Platform == JobPlatform.CAREER_PAGE).Status.Should().Be(PlatformPostStatus.LIVE);

        var marked = await sut.MarkAsPostedAsync(
            7,
            JobPlatform.LINKEDIN,
            new MarkPlatformPostedRequest("https://www.linkedin.com/jobs/view/12345"),
            "hr@pravion.example",
            "127.0.0.1");

        marked.Status.Should().Be(PlatformPostStatus.POSTED);
        marked.ExternalUrl.Should().Be("https://www.linkedin.com/jobs/view/12345");
        posts[1].PostedAt.Should().Be(_clock.UtcNow);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-PLT-03")]
    public async Task Should_RejectInvalidExternalUrlAndDraftJobs_When_MarkingOrViewing()
    {
        var draft = new Job { Id = 8, TenantId = 1, Status = JobStatus.DRAFT };
        _repo.GetJobByIdAsync(8, Arg.Any<CancellationToken>()).Returns(draft);
        _repo.GetJobByIdAsync(7, Arg.Any<CancellationToken>()).Returns(new Job
        {
            Id = 7,
            TenantId = 1,
            JobCode = "JOB0007",
            PlatformsJson = "[\"LINKEDIN\"]",
            Status = JobStatus.OPEN
        });
        _repo.GetPlatformPostAsync(7, JobPlatform.LINKEDIN, Arg.Any<CancellationToken>())
            .Returns(new JobPlatformPost { Id = 2, TenantId = 1, JobId = 7, Platform = JobPlatform.LINKEDIN });

        var sut = CreateSut();

        var actDraft = () => sut.GetJobPlatformPostsAsync(8);
        (await actDraft.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(409);

        var actBadUrl = () => sut.MarkAsPostedAsync(7, JobPlatform.LINKEDIN, new MarkPlatformPostedRequest("javascript:alert(1)"), "hr", "127.0.0.1");
        (await actBadUrl.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(400);

        var now = _clock.UtcNow;
        _repo.ListRecentAuditLogsAsync(200, Arg.Any<CancellationToken>()).Returns([
            new AuditLogItemDto(1, "hr", "PLATFORM_MARKED_POSTED", "JobPlatformPost", "JOB0007:LINKEDIN", null, "127.0.0.1", now)
        ]);
        var audits = await sut.ListAuditLogsAsync(500);
        audits.Should().ContainSingle(a => a.Action == "PLATFORM_MARKED_POSTED");
    }
}
