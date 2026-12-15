using FluentAssertions;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Domain.Tests;

public sealed class ApplicationDomainTests
{
    [Fact]
    [Trait("TestId", "TC-API-06")]
    [Trait("Requirement", "FR-API-06")]
    public void Should_FormatApplicationCodeWithYearAndFourDigitSequence_When_Generated()
    {
        DomainApplication.FormatApplicationCode(2026, 1).Should().Be("APP-2026-0001");
        DomainApplication.FormatApplicationCode(2026, 42).Should().Be("APP-2026-0042");
    }

    [Fact]
    [Trait("TestId", "TC-API-12")]
    [Trait("Requirement", "FR-APP-04")]
    public void Should_DeriveSourceLabelFromUtmSource_When_MappingSources()
    {
        DomainApplication.DeriveSourceLabel("linkedin").Should().Be("LinkedIn");
        DomainApplication.DeriveSourceLabel(" LINKEDIN ").Should().Be("LinkedIn");
        DomainApplication.DeriveSourceLabel("naukri").Should().Be("Naukri.com");
        DomainApplication.DeriveSourceLabel("indeed").Should().Be("Career Website");
        DomainApplication.DeriveSourceLabel(null).Should().Be("Career Website");
        DomainApplication.DeriveSourceLabel("").Should().Be("Career Website");
    }

    [Fact]
    [Trait("TestId", "TC-APP-04")]
    [Trait("Requirement", "FR-STS-01")]
    public void Should_EnforceValidTransitionsAndThrow409OnInvalidMove_When_ChangingStatus()
    {
        // Arrange
        var app = new DomainApplication { Status = ApplicationStatus.Applied };

        // Act: Applied -> Shortlisted -> InterviewScheduled -> Hired
        app.Shortlist().Should().Be(ApplicationStatus.Applied);
        app.Status.Should().Be(ApplicationStatus.Shortlisted);
        app.MarkInterviewScheduled().Should().Be(ApplicationStatus.Shortlisted);
        app.Status.Should().Be(ApplicationStatus.InterviewScheduled);
        app.Hire().Should().Be(ApplicationStatus.InterviewScheduled);
        app.Status.Should().Be(ApplicationStatus.Hired);

        // Terminal Hired cannot reject
        var rejectHired = () => app.Reject();
        rejectHired.Should().Throw<DomainException>().Which.Code.Should().Be("INVALID_TRANSITION");

        // Rejected -> Shortlisted throws 409 INVALID_TRANSITION
        var rejectedApp = new DomainApplication { Status = ApplicationStatus.Applied };
        rejectedApp.Reject();
        rejectedApp.Status.Should().Be(ApplicationStatus.Rejected);

        var act = () => rejectedApp.Shortlist();
        var ex = act.Should().Throw<DomainException>().Which;
        ex.HttpStatus.Should().Be(409);
        ex.Code.Should().Be("INVALID_TRANSITION");
    }

    [Fact]
    [Trait("Requirement", "FR-API-06")]
    [Trait("Requirement", "FR-STS-02")]
    public void Should_StoreApplicationAndHistoryProperties_When_Constructed()
    {
        // Arrange & Act
        var now = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);
        var app = new DomainApplication
        {
            Id = 1,
            TenantId = 1,
            JobId = 7,
            ApplicationCode = "APP-2026-0001",
            FullName = "Riya Patel",
            Email = "riya@example.com",
            EmailNormalized = "riya@example.com",
            TotalExperienceYears = 4.5m,
            SkillsText = ".NET, MySQL",
            ResumeFileId = 10,
            CoverLetterFileId = 11,
            ConsentAcceptedAt = now,
            SourceLabel = "LinkedIn",
            UtmSource = "linkedin",
            UtmMedium = "job_listing",
            UtmCampaign = "JOB0007",
            CreatedAt = now
        };
        var history = new Platform.Domain.Entities.ApplicationStatusHistory
        {
            TenantId = 1,
            ApplicationId = 1,
            FromStatus = null,
            ToStatus = ApplicationStatus.Applied,
            Note = "Submitted",
            ChangedBy = "applicant",
            ChangedAt = now
        };

        // Assert
        app.JobId.Should().Be(7);
        app.FullName.Should().Be("Riya Patel");
        app.Email.Should().Be("riya@example.com");
        app.EmailNormalized.Should().Be("riya@example.com");
        app.TotalExperienceYears.Should().Be(4.5m);
        app.SkillsText.Should().Be(".NET, MySQL");
        app.ResumeFileId.Should().Be(10);
        app.CoverLetterFileId.Should().Be(11);
        app.ConsentAcceptedAt.Should().Be(now);
        app.SourceLabel.Should().Be("LinkedIn");
        app.UtmSource.Should().Be("linkedin");
        app.UtmMedium.Should().Be("job_listing");
        app.UtmCampaign.Should().Be("JOB0007");
        app.CreatedAt.Should().Be(now);

        history.TenantId.Should().Be(1);
        history.ApplicationId.Should().Be(1);
        history.FromStatus.Should().BeNull();
        history.ToStatus.Should().Be(ApplicationStatus.Applied);
        history.Note.Should().Be("Submitted");
        history.ChangedBy.Should().Be("applicant");
        history.ChangedAt.Should().Be(now);
    }
}
