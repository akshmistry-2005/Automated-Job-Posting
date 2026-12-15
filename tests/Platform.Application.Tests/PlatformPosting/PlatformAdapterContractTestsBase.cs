using FluentAssertions;
using Platform.Application.Features.PlatformPosting;
using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Application.Tests.PlatformPosting;

public abstract class PlatformAdapterContractTestsBase
{
    protected abstract IPlatformAdapter CreateAdapter(JobPlatform platform);

    protected static PlatformPublishContext SampleContext() =>
        new(
            new Job
            {
                Id = 7,
                JobCode = "JOB0007",
                Title = "Senior .NET Developer",
                Department = "Engineering",
                Designation = "Manager",
                Location = "Ahmedabad",
                YearsExperienceText = "5-8 years",
                Vacancies = 2,
                SkillsJson = "[\".NET\", \"MySQL\"]",
                DescriptionText = "Build hiring APIs.",
                Status = JobStatus.OPEN
            },
            new TenantSetting
            {
                CompanyName = "Pravion Technologies",
                CareerSiteBaseUrl = "https://careers.pravion.com/"
            });

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-PLT-01")]
    [Trait("TestId", "TC-PLT-04")]
    [Trait("Requirement", "FR-PLT-02")]
    [Trait("Requirement", "FR-PLT-04")]
    public async Task Should_BuildEncodedApplyLinksAndExpectedStatuses_When_PublishingThroughAdapterContract()
    {
        var context = SampleContext();

        var careerAdapter = CreateAdapter(JobPlatform.CAREER_PAGE);
        var linkedInAdapter = CreateAdapter(JobPlatform.LINKEDIN);
        var naukriAdapter = CreateAdapter(JobPlatform.NAUKRI);

        var career = await careerAdapter.PublishAsync(context);
        var linkedIn = await linkedInAdapter.PublishAsync(context);
        var naukri = await naukriAdapter.PublishAsync(context);

        career.InitialStatus.Should().Be(PlatformPostStatus.LIVE);
        career.ApplyUrl.Should().Be("https://careers.pravion.com/careers/JOB0007");

        linkedIn.InitialStatus.Should().Be(PlatformPostStatus.READY_TO_POST);
        linkedIn.ApplyUrl.Should().Be("https://careers.pravion.com/careers/JOB0007/apply?src=linkedin&utm_source=linkedin");
        linkedIn.ListingText.Should().Contain(linkedIn.ApplyUrl);

        naukri.InitialStatus.Should().Be(PlatformPostStatus.READY_TO_POST);
        naukri.ApplyUrl.Should().Be("https://careers.pravion.com/careers/JOB0007?utm_source=naukri&utm_medium=job_listing&utm_campaign=JOB0007");
        naukri.ListingText.Should().Contain(naukri.ApplyUrl);

        await linkedInAdapter.CloseAsync(context.Job.Id);
        (await linkedInAdapter.GetStatusAsync(context.Job.Id, null)).Should().Be(PlatformPostStatus.READY_TO_POST);
    }
}

public sealed class ManualPlatformAdapterTests : PlatformAdapterContractTestsBase
{
    protected override IPlatformAdapter CreateAdapter(JobPlatform platform) =>
        new ManualPlatformAdapter(platform);
}
