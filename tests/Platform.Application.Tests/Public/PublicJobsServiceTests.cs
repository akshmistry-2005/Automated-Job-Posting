using FluentAssertions;
using NSubstitute;
using Platform.Application.Features.Public;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Tests.Public;

public sealed class PublicJobsServiceTests
{
    private readonly IPublicJobsRepository _repo = Substitute.For<IPublicJobsRepository>();

    private PublicJobsService CreateSut() => new(_repo);

    private static List<Job> SampleJobs() =>
    [
        new()
        {
            Id = 1, TenantId = 1, JobCode = "JOB0001", Title = "Senior .NET Developer",
            Designation = "Manager", Department = "Engineering", Location = "Ahmedabad",
            YearsExperienceText = "5-8 years", Vacancies = 2, PostingDate = new DateOnly(2026, 12, 4),
            SkillsJson = "[\".NET\",\"MySQL\"]", DescriptionHtml = "<p>Build APIs</p>",
            DescriptionText = new string('A', 250),
            PlatformsJson = "[\"CAREER_PAGE\",\"LINKEDIN\"]", Status = JobStatus.OPEN,
            UpdatedAt = new DateTime(2026, 12, 4, 9, 30, 0, DateTimeKind.Utc)
        },
        new()
        {
            Id = 2, TenantId = 1, JobCode = "JOB0002", Title = "Sales Manager",
            Designation = "Lead", Department = "Sales", Location = "Pune",
            YearsExperienceText = "3-5 years", Vacancies = 1, PostingDate = new DateOnly(2026, 12, 3),
            SkillsJson = "[\"B2B\"]", DescriptionHtml = "<p>Grow accounts</p>",
            DescriptionText = "Grow accounts",
            PlatformsJson = "[\"CAREER_PAGE\"]", Status = JobStatus.CLOSED,
            UpdatedAt = new DateTime(2026, 12, 3, 9, 30, 0, DateTimeKind.Utc)
        },
        new()
        {
            Id = 3, TenantId = 1, JobCode = "JOB0003", Title = "LinkedIn Only Role",
            Designation = "Analyst", Department = "Operations", Location = "Mumbai",
            YearsExperienceText = "2-4 years", Vacancies = 1, PostingDate = new DateOnly(2026, 12, 2),
            SkillsJson = "[\"Excel\"]", DescriptionHtml = "<p>Analyze</p>",
            DescriptionText = "Analyze",
            PlatformsJson = "[\"LINKEDIN\"]", Status = JobStatus.OPEN,
            UpdatedAt = new DateTime(2026, 12, 2, 9, 30, 0, DateTimeKind.Utc)
        }
    ];

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-API-02")]
    [Trait("TestId", "TC-API-03")]
    [Trait("Requirement", "FR-API-02")]
    public async Task Should_ReturnOnlyOpenCareerPageJobsWithFiltersAndMax200Summary_When_ListingPublicJobs()
    {
        // Arrange
        _repo.ListNonDraftJobsAsync(Arg.Any<CancellationToken>()).Returns(SampleJobs());
        var sut = CreateSut();

        // Act
        var all = await sut.ListJobsAsync(new PublicJobsQuery(null, null, null, 1, 10));
        var filtered = await sut.ListJobsAsync(new PublicJobsQuery("developer", "Engineering", "Ahmedabad", 1, 10));

        // Assert
        all.Total.Should().Be(1);
        all.Items.Should().ContainSingle(i => i.JobId == "JOB0001");
        all.Items[0].Summary.Length.Should().BeLessThanOrEqualTo(200);
        all.Filters.Departments.Should().BeEquivalentTo(["Engineering"]);
        all.Filters.Locations.Should().BeEquivalentTo(["Ahmedabad"]);
        filtered.Items.Should().ContainSingle(i => i.JobId == "JOB0001");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-API-04")]
    [Trait("Requirement", "FR-API-03")]
    public async Task Should_ReturnClosedDetailAnd404ForNonCareerOrMissing_When_GettingJobDetail()
    {
        // Arrange
        var jobs = SampleJobs();
        _repo.FindNonDraftByCodeAsync("JOB0002", Arg.Any<CancellationToken>()).Returns(jobs[1]);
        _repo.FindNonDraftByCodeAsync("JOB0003", Arg.Any<CancellationToken>()).Returns(jobs[2]);
        _repo.FindNonDraftByCodeAsync("JOB9999", Arg.Any<CancellationToken>()).Returns((Job?)null);
        var sut = CreateSut();

        // Act
        var closed = await sut.GetJobDetailAsync("JOB0002");
        var actNonCareer = () => sut.GetJobDetailAsync("JOB0003");
        var actUnknown = () => sut.GetJobDetailAsync("JOB9999");

        // Assert
        closed.State.Should().Be("CLOSED");
        (await actNonCareer.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("JOB_NOT_FOUND");
        (await actUnknown.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("JOB_NOT_FOUND");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-API-01")]
    public async Task Should_ReturnOnlyOpenCareerPageJobs_When_GettingSitemapData()
    {
        // Arrange
        _repo.ListNonDraftJobsAsync(Arg.Any<CancellationToken>()).Returns(SampleJobs());
        var sut = CreateSut();

        // Act
        var sitemap = await sut.GetSitemapDataAsync();

        // Assert
        sitemap.Jobs.Should().ContainSingle(j => j.JobId == "JOB0001");
    }
}
