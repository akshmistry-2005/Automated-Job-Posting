using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Emails;
using Platform.Application.Features.EvaluationAndOnboarding;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Tests.Evaluation;

public sealed class EvaluationServiceTests
{
    private readonly IEvaluationAndOnboardingRepository _repo = Substitute.For<IEvaluationAndOnboardingRepository>();
    private readonly ITemplateRenderer _renderer = new TemplateRenderer();
    private readonly IHtmlSanitizerService _sanitizer = Substitute.For<IHtmlSanitizerService>();
    private readonly ITenantContext _tenant = Substitute.For<ITenantContext>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    public EvaluationServiceTests()
    {
        _tenant.TenantId.Returns(1L);
        _clock.UtcNow.Returns(new DateTime(2026, 12, 8, 4, 0, 0, DateTimeKind.Utc));
        _sanitizer.Sanitize(Arg.Any<string>()).Returns(c => c.Arg<string>());
        _repo.GetEmailConnectionAsync(Arg.Any<CancellationToken>()).Returns(new EmailConnection { TenantId = 1, Host = "127.0.0.1", Port = 1025 });
        _repo.GetTenantSettingsAsync(Arg.Any<CancellationToken>()).Returns(new TenantSetting
        {
            TenantId = 1,
            CompanyName = "Pravion Technologies",
            HrName = "Neha Kulkarni",
            HrEmail = "hr@pravion.example"
        });
    }

    private EvaluationService CreateSut() =>
        new(_repo, _renderer, _sanitizer, _tenant, _audit, _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EVA-01")]
    [Trait("TestId", "TC-EVA-02")]
    [Trait("TestId", "TC-EVA-04")]
    [Trait("TestId", "TC-ONB-01")]
    [Trait("Requirement", "FR-EVA-04")]
    [Trait("Requirement", "FR-EVA-05")]
    [Trait("Requirement", "FR-ONB-01")]
    public async Task Should_RejectNonInterviewScheduledCreateOfferOnboardingOnceAndFlagVacancyWarning_When_Hiring()
    {
        var job = new Job { Id = 7, TenantId = 1, JobCode = "JOB0007", Title = ".NET Dev", Vacancies = 1 };
        var shortlisted = new DomainApplication { Id = 1, TenantId = 1, JobId = 7, Status = ApplicationStatus.Shortlisted };
        var scheduled = new DomainApplication
        {
            Id = 2,
            TenantId = 1,
            JobId = 7,
            ApplicationCode = "APP-2026-0002",
            FullName = "Asha Patel",
            Email = "asha@example.com",
            Status = ApplicationStatus.InterviewScheduled
        };

        _repo.GetJobByIdAsync(7, Arg.Any<CancellationToken>()).Returns(job);
        _repo.GetApplicationByIdAsync(1, Arg.Any<CancellationToken>()).Returns(shortlisted);
        _repo.GetApplicationByIdAsync(2, Arg.Any<CancellationToken>()).Returns(scheduled);
        _repo.CountHiredForJobAsync(7, Arg.Any<CancellationToken>()).Returns(1);
        _repo.GetOnboardingCaseByApplicationIdAsync(2, Arg.Any<CancellationToken>()).Returns((OnboardingCase?)null);

        var sut = CreateSut();

        // Shortlisted cannot be hired (TC-EVA-01)
        var actShort = () => sut.HireAsync(1, new HireRequest("2027-01-04", "Offer", "<p>{{joining_date}}</p>"), "hr", "127.0.0.1");
        (await actShort.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(409);

        // InterviewScheduled hires cleanly, sets vacancyWarning true without blocking (TC-EVA-04), creates 3 docs
        var hired = await sut.HireAsync(
            2,
            new HireRequest("2027-01-04", "Offer for {{job_title}}", "<p>Welcome {{candidate_name}} on {{joining_date}}</p>"),
            "hr@pravion.example",
            "127.0.0.1");

        scheduled.Status.Should().Be(ApplicationStatus.Hired);
        hired.Status.Should().Be(ApplicationStatus.Hired);
        hired.VacancyWarning.Should().BeTrue();
        hired.JoiningDate.Should().Be(new DateOnly(2027, 1, 4));
        await _repo.Received(1).AddOfferAsync(Arg.Any<Offer>(), Arg.Any<CancellationToken>());
        await _repo.Received(1).AddOutboxAsync(Arg.Is<EmailOutbox>(o => o.BodyHtml.Contains("04-01-2027")), Arg.Any<CancellationToken>());
        await _repo.Received(1).AddOnboardingCaseAsync(Arg.Any<OnboardingCase>(), Arg.Any<CancellationToken>());
        await _repo.Received(1).AddOnboardingDocumentsAsync(
            Arg.Is<IEnumerable<OnboardingDocument>>(d => d.Count() == 3),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-EVA-01")]
    [Trait("Requirement", "FR-EVA-02")]
    [Trait("Requirement", "FR-EVA-03")]
    [Trait("Requirement", "FR-EVA-06")]
    public async Task Should_ListJobsGetDetailSaveNotesAndPreviewOffer_When_Evaluating()
    {
        var job = new Job { Id = 7, TenantId = 1, JobCode = "JOB0007", Title = ".NET Dev", Vacancies = 2, YearsExperienceText = "5 yrs", DescriptionText = "Build" };
        var cand = new DomainApplication { Id = 2, TenantId = 1, JobId = 7, ApplicationCode = "APP-2026-0002", FullName = "Asha", Email = "asha@example.com", Status = ApplicationStatus.InterviewScheduled };

        _repo.ListEvaluationJobsAsync(Arg.Any<CancellationToken>()).Returns([new EvaluationJobCardDto(7, "JOB0007", ".NET Dev", JobStatus.OPEN, 2, 1, 2)]);
        _repo.GetJobByIdAsync(7, Arg.Any<CancellationToken>()).Returns(job);
        _repo.ListInterviewScheduledForJobAsync(7, Arg.Any<CancellationToken>()).Returns([cand]);
        _repo.CountHiredForJobAsync(7, Arg.Any<CancellationToken>()).Returns(2);
        _repo.GetApplicationByIdAsync(2, Arg.Any<CancellationToken>()).Returns(cand);

        var sut = CreateSut();

        var jobs = await sut.ListEvaluationJobsAsync();
        var detail = await sut.GetJobEvaluationAsync(7);
        var noted = await sut.SaveEvaluationNotesAsync(2, new SaveEvaluationNotesRequest(5, "Strong systems"), "hr", "127.0.0.1");
        var preview = await sut.PreviewOfferAsync(2, new PreviewOfferRequest("2027-01-04", "Offer {{job_id}}", "<p>{{candidate_name}} {{joining_date}}</p>"));

        jobs.Should().ContainSingle();
        detail.VacancyWarning.Should().BeTrue();
        noted.EvaluationRating.Should().Be(5);
        preview.Subject.Should().Be("Offer JOB0007");
        preview.BodyHtml.Should().Contain("04-01-2027");
    }
}
