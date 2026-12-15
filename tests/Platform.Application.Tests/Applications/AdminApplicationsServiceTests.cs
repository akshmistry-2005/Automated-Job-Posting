using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Applications;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Tests.Applications;

public sealed class AdminApplicationsServiceTests
{
    private readonly IAdminApplicationsRepository _repo = Substitute.For<IAdminApplicationsRepository>();
    private readonly IFileStore _fileStore = Substitute.For<IFileStore>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    public AdminApplicationsServiceTests()
    {
        _clock.UtcNow.Returns(new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc));
    }

    private AdminApplicationsService CreateSut() => new(_repo, _fileStore, _audit, _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-APP-01")]
    [Trait("Requirement", "FR-APP-01")]
    [Trait("Requirement", "FR-APP-02")]
    public async Task Should_ReturnPostedJobsWithLiveApplicationAndShortlistedCounts_When_ListingPostedJobs()
    {
        // Arrange
        var job = new Job
        {
            Id = 5,
            TenantId = 1,
            JobCode = "JOB0005",
            Title = "Backend Engineer",
            Location = "Ahmedabad",
            PlatformsJson = "[\"CAREER_PAGE\",\"LINKEDIN\"]",
            PostingDate = new DateOnly(2026, 12, 4),
            Vacancies = 2,
            Status = JobStatus.OPEN,
            DescriptionHtml = "<p>Build APIs</p>"
        };
        _repo.ListNonDraftJobsAsync(Arg.Any<CancellationToken>()).Returns([job]);
        _repo.GetApplicationCountsByJobAsync(Arg.Any<CancellationToken>())
            .Returns([new JobApplicationCounts(5, 4, 2)]);

        var sut = CreateSut();

        // Act
        var cards = await sut.ListPostedJobsAsync();

        // Assert
        cards.Should().ContainSingle();
        cards[0].JobCode.Should().Be("JOB0005");
        cards[0].TotalApplications.Should().Be(4);
        cards[0].ShortlistedCount.Should().Be(2);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-APP-02")]
    [Trait("Requirement", "FR-APP-03")]
    public async Task Should_NormalizeSourceFilterAndPassToRepository_When_ListingJobApplications()
    {
        // Arrange
        var job = new Job { Id = 5, JobCode = "JOB0005", Title = "Backend Engineer", Status = JobStatus.OPEN };
        _repo.GetNonDraftJobByIdAsync(5, Arg.Any<CancellationToken>()).Returns(job);
        _repo.ListApplicationsForJobAsync(5, "LinkedIn", Arg.Any<CancellationToken>())
            .Returns([new DomainApplication { Id = 1, ApplicationCode = "APP-2026-0001", FullName = "Riya", SourceLabel = "LinkedIn", Status = ApplicationStatus.Applied }]);
        _repo.ListApplicationsForJobAsync(5, null, Arg.Any<CancellationToken>()).Returns([]);

        var sut = CreateSut();

        // Act
        var linkedin = await sut.ListJobApplicationsAsync(5, "LinkedIn");
        var all = await sut.ListJobApplicationsAsync(5, "All");

        // Assert
        linkedin.Items.Should().ContainSingle(i => i.SourceLabel == "LinkedIn");
        all.Items.Should().BeEmpty();
        await _repo.Received(1).ListApplicationsForJobAsync(5, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-APP-03")]
    [Trait("TestId", "TC-APP-05")]
    [Trait("Requirement", "FR-APP-07")]
    [Trait("Requirement", "FR-APP-08")]
    [Trait("Requirement", "FR-STS-02")]
    public async Task Should_ShortlistAndRejectWithHistoryRows_When_ActionsExecuted()
    {
        // Arrange
        var job = new Job { Id = 5, JobCode = "JOB0005", Title = "Backend Engineer", Status = JobStatus.OPEN };
        var app = new DomainApplication
        {
            Id = 9,
            TenantId = 1,
            JobId = 5,
            ApplicationCode = "APP-2026-0009",
            FullName = "Riya Patel",
            Email = "riya@example.com",
            ResumeFileId = 101,
            CoverLetterFileId = 102,
            Status = ApplicationStatus.Applied
        };
        _repo.GetApplicationByIdAsync(9, Arg.Any<CancellationToken>()).Returns(app);
        _repo.GetNonDraftJobByIdAsync(5, Arg.Any<CancellationToken>()).Returns(job);
        _repo.GetFileByIdAsync(101, Arg.Any<CancellationToken>()).Returns(new FileRecord { Id = 101, OriginalName = "cv.pdf" });
        _repo.GetFileByIdAsync(102, Arg.Any<CancellationToken>()).Returns(new FileRecord { Id = 102, OriginalName = "cl.pdf" });
        _repo.ListStatusHistoryAsync(9, Arg.Any<CancellationToken>()).Returns([]);

        var sut = CreateSut();

        // Act: shortlist
        var shortlisted = await sut.ShortlistAsync(9, "1", "127.0.0.1");

        // Assert
        shortlisted.Status.Should().Be(ApplicationStatus.Shortlisted);
        await _repo.Received(1).AddStatusHistoryAsync(
            Arg.Is<ApplicationStatusHistory>(h =>
                h.FromStatus == ApplicationStatus.Applied &&
                h.ToStatus == ApplicationStatus.Shortlisted &&
                h.ChangedBy == "1"),
            Arg.Any<CancellationToken>());

        // Act: reject with optional note
        var rejected = await sut.RejectAsync(9, "Role filled", "1", "127.0.0.1");
        rejected.Status.Should().Be(ApplicationStatus.Rejected);
        await _repo.Received(1).AddStatusHistoryAsync(
            Arg.Is<ApplicationStatusHistory>(h =>
                h.FromStatus == ApplicationStatus.Shortlisted &&
                h.ToStatus == ApplicationStatus.Rejected &&
                h.Note == "Role filled"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-APP-09")]
    [Trait("Requirement", "FR-APP-11")]
    [Trait("Requirement", "NFR-PRIV-01")]
    public async Task Should_HardDeleteApplicationAndBothFiles_When_DeletedOnRequest()
    {
        // Arrange
        var app = new DomainApplication
        {
            Id = 9,
            TenantId = 1,
            JobId = 5,
            ApplicationCode = "APP-2026-0009",
            ResumeFileId = 101,
            CoverLetterFileId = 102
        };
        var resume = new FileRecord { Id = 101, StorageKey = "tenant-1/resume/r1", OriginalName = "r.pdf" };
        var cover = new FileRecord { Id = 102, StorageKey = "tenant-1/cover_letter/c1", OriginalName = "c.pdf" };

        _repo.GetApplicationByIdAsync(9, Arg.Any<CancellationToken>()).Returns(app);
        _repo.GetFileByIdAsync(101, Arg.Any<CancellationToken>()).Returns(resume);
        _repo.GetFileByIdAsync(102, Arg.Any<CancellationToken>()).Returns(cover);

        var sut = CreateSut();

        // Act
        await sut.DeleteApplicationAsync(9, "1", "127.0.0.1");

        // Assert
        await _fileStore.Received(1).DeleteAsync("tenant-1/resume/r1", Arg.Any<CancellationToken>());
        await _fileStore.Received(1).DeleteAsync("tenant-1/cover_letter/c1", Arg.Any<CancellationToken>());
        await _repo.Received(1).DeleteApplicationCascadeAsync(
            app,
            Arg.Is<IReadOnlyList<FileRecord>>(f => f.Count == 2),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-APP-09")]
    public async Task Should_Throw404_When_ApplicationOrFileMissing()
    {
        // Arrange
        _repo.GetApplicationByIdAsync(999, Arg.Any<CancellationToken>()).Returns((DomainApplication?)null);
        var sut = CreateSut();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<DomainException>(() => sut.GetApplicationFileAsync(999, false));
        ex.HttpStatus.Should().Be(404);
    }
}
