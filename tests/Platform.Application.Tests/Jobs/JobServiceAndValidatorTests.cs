using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Jobs;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Tests.Jobs;

public sealed class JobServiceAndValidatorTests
{
    private readonly IJobRepository _repo = Substitute.For<IJobRepository>();
    private readonly ICounterService _counter = Substitute.For<ICounterService>();
    private readonly IHtmlSanitizerService _sanitizer = Substitute.For<IHtmlSanitizerService>();
    private readonly ITenantContext _tenantContext = Substitute.For<ITenantContext>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    private JobService CreateSut() => new(_repo, _counter, _sanitizer, _tenantContext, _audit, _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-JOB-04")]
    [Trait("Requirement", "FR-JOB-03")]
    public void Should_RejectEmptyTitleZeroVacanciesNoSkillsNoPlatformAndEmptyDescription_When_ValidatingJob()
    {
        // Arrange
        var validator = new CreateOrUpdateJobRequestValidator();
        var invalid = new CreateOrUpdateJobRequest(
            new DateOnly(2026, 12, 4),
            "",
            "Engineering",
            "Developer",
            "Ahmedabad",
            "3-5 years",
            0,
            [],
            "",
            []);

        // Act
        var result = validator.Validate(invalid);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateOrUpdateJobRequest.Title));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateOrUpdateJobRequest.Vacancies));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateOrUpdateJobRequest.Skills));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateOrUpdateJobRequest.DescriptionHtml));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateOrUpdateJobRequest.Platforms));
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-JOB-01")]
    [Trait("TestId", "TC-JOB-03")]
    [Trait("Requirement", "FR-JOB-01")]
    [Trait("Requirement", "FR-SET-07")]
    public async Task Should_AssignSequentialJobCodesUsingTenantPadWidth_When_CreatingDrafts()
    {
        // Arrange
        var now = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);
        _clock.UtcNow.Returns(now);
        _tenantContext.TenantId.Returns(1L);
        _repo.GetCurrentTenantAsync(Arg.Any<CancellationToken>())
            .Returns(new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", JobIdPadWidth = 4 });
        _counter.NextAsync(1L, "JOB", Arg.Any<CancellationToken>()).Returns(1L, 2L);
        _sanitizer.Sanitize(Arg.Any<string>()).Returns("<p>Build APIs</p>");
        _sanitizer.ToPlainText(Arg.Any<string>()).Returns("Build APIs");

        var sut = CreateSut();
        var req = new CreateOrUpdateJobRequest(
            new DateOnly(2026, 12, 4),
            "Senior .NET Developer",
            "Engineering",
            "Manager",
            "Ahmedabad",
            "3-5 years",
            2,
            [".NET", "MySQL"],
            "<p>Build APIs</p>",
            [JobPlatform.CAREER_PAGE, JobPlatform.LINKEDIN]);

        // Act
        var first = await sut.CreateDraftAsync(req, "1", "127.0.0.1");
        var second = await sut.CreateDraftAsync(req, "1", "127.0.0.1");

        // Assert
        first.JobCode.Should().Be("JOB0001");
        first.Status.Should().Be(JobStatus.DRAFT);
        second.JobCode.Should().Be("JOB0002");

        // Width 5 check
        _repo.GetCurrentTenantAsync(Arg.Any<CancellationToken>())
            .Returns(new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", JobIdPadWidth = 5 });
        _repo.PeekCurrentCounterAsync("JOB", Arg.Any<CancellationToken>()).Returns(0L);
        var nextPreview = await sut.GetNextJobIdAsync();
        nextPreview.JobCode.Should().Be("JOB00001");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-JOB-05")]
    [Trait("Requirement", "FR-JOB-08")]
    public async Task Should_CreatePlatformPostsOnConfirmAndRejectEditsAfterClose_When_JobLifecycleRuns()
    {
        // Arrange
        var now = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);
        _clock.UtcNow.Returns(now);
        _tenantContext.TenantId.Returns(1L);
        var job = new Job
        {
            Id = 10,
            TenantId = 1,
            JobCode = "JOB0001",
            Title = "Senior .NET Developer",
            PlatformsJson = "[\"CAREER_PAGE\",\"LINKEDIN\",\"NAUKRI\"]",
            SkillsJson = "[\".NET\"]",
            Status = JobStatus.DRAFT
        };
        _repo.GetByIdAsync(10, Arg.Any<CancellationToken>()).Returns(job);
        _sanitizer.Sanitize(Arg.Any<string>()).Returns("<p>Updated</p>");
        _sanitizer.ToPlainText(Arg.Any<string>()).Returns("Updated");

        var sut = CreateSut();

        // Act: confirm
        var confirmed = await sut.ConfirmJobAsync(10, "1", "127.0.0.1");

        // Assert
        confirmed.Status.Should().Be(JobStatus.OPEN);
        await _repo.Received(1).AddPlatformPostsAsync(
            Arg.Is<IEnumerable<JobPlatformPost>>(posts =>
                posts.Count(p => p.Platform == JobPlatform.CAREER_PAGE && p.Status == PlatformPostStatus.LIVE) == 1 &&
                posts.Count(p => p.Platform == JobPlatform.LINKEDIN && p.Status == PlatformPostStatus.READY_TO_POST) == 1 &&
                posts.Count(p => p.Platform == JobPlatform.NAUKRI && p.Status == PlatformPostStatus.READY_TO_POST) == 1),
            Arg.Any<CancellationToken>());

        // Act: close
        var closed = await sut.CloseJobAsync(10, "1", "127.0.0.1");
        closed.Status.Should().Be(JobStatus.CLOSED);

        // Act: editing closed job fails with 409
        var editClosed = () => sut.UpdateJobAsync(
            10,
            new CreateOrUpdateJobRequest(
                new DateOnly(2026, 12, 4), "New", "Eng", "Dev", "Pune", "2-4 years", 1, [".NET"], "<p>Hi</p>", [JobPlatform.CAREER_PAGE]),
            "1",
            "127.0.0.1");
        var ex = await editClosed.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(409);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-JOB-06")]
    [Trait("Requirement", "FR-JOB-07")]
    public async Task Should_ListGetAndUpdateOpenJobWithExperienceParsing_When_ValidRequestsSent()
    {
        // Arrange
        var now = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);
        _clock.UtcNow.Returns(now);
        _tenantContext.TenantId.Returns(1L);
        var job = new Job
        {
            Id = 20,
            TenantId = 1,
            JobCode = "JOB0020",
            PostingDate = new DateOnly(2026, 12, 4),
            Title = "Tech Lead",
            Department = "Engineering",
            Designation = "Lead",
            Location = "Pune",
            YearsExperienceText = "5+ years",
            Vacancies = 1,
            SkillsJson = "[\".NET\"]",
            DescriptionHtml = "<p>Lead</p>",
            DescriptionText = "Lead",
            PlatformsJson = "[\"CAREER_PAGE\"]",
            Status = JobStatus.OPEN,
            UpdatedAt = now
        };
        _repo.ListAdminJobsAsync(Arg.Any<CancellationToken>()).Returns([job]);
        _repo.GetByIdAsync(20, Arg.Any<CancellationToken>()).Returns(job);
        _sanitizer.Sanitize(Arg.Any<string>()).Returns("<p>Updated lead</p>");
        _sanitizer.ToPlainText("<p>Updated lead</p>").Returns("Updated lead");

        var sut = CreateSut();

        // Act
        var list = await sut.ListJobsAsync();
        var detail = await sut.GetJobAsync(20);
        var updated = await sut.UpdateJobAsync(
            20,
            new CreateOrUpdateJobRequest(
                new DateOnly(2026, 12, 4), "Principal Lead", "Engineering", "Principal", "Pune", "5+ years", 2, [".NET", "Angular"], "<p>Updated lead</p>", [JobPlatform.CAREER_PAGE]),
            "1",
            "127.0.0.1");

        // Assert
        list.Should().ContainSingle(j => j.JobCode == "JOB0020");
        detail.Title.Should().Be("Tech Lead");
        updated.Title.Should().Be("Principal Lead");
        job.ExpMin.Should().Be(5);
        job.ExpMax.Should().BeNull();
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-JOB-09")]
    public async Task Should_RejectEmptySanitizedDescription_When_OnlyScriptTagsProvided()
    {
        // Arrange
        _tenantContext.TenantId.Returns(1L);
        _repo.GetCurrentTenantAsync(Arg.Any<CancellationToken>())
            .Returns(new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", JobIdPadWidth = 4 });
        _sanitizer.Sanitize("<script>alert(1)</script>").Returns(string.Empty);
        _sanitizer.ToPlainText(string.Empty).Returns(string.Empty);

        var sut = CreateSut();
        var req = new CreateOrUpdateJobRequest(
            new DateOnly(2026, 12, 4), "Role", "Eng", "Dev", "Pune", "2 years", 1, [".NET"], "<script>alert(1)</script>", [JobPlatform.CAREER_PAGE]);

        // Act
        var act = () => sut.CreateDraftAsync(req, "1", "127.0.0.1");

        // Assert
        var ex = await act.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(400);
    }
}
