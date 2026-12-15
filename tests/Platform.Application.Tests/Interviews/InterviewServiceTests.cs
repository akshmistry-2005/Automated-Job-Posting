using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Emails;
using Platform.Application.Features.Interviews;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Tests.Interviews;

public sealed class InterviewServiceTests
{
    private readonly IGoogleAndInterviewRepository _repo = Substitute.For<IGoogleAndInterviewRepository>();
    private readonly ITemplateRenderer _renderer = new TemplateRenderer();
    private readonly IHtmlSanitizerService _sanitizer = Substitute.For<IHtmlSanitizerService>();
    private readonly IGoogleOAuthClient _oauth = Substitute.For<IGoogleOAuthClient>();
    private readonly IGoogleCalendarService _calendar = Substitute.For<IGoogleCalendarService>();
    private readonly ISecretEncryptionService _encryption = Substitute.For<ISecretEncryptionService>();
    private readonly ITenantContext _tenant = Substitute.For<ITenantContext>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    public InterviewServiceTests()
    {
        _tenant.TenantId.Returns(1L);
        _clock.UtcNow.Returns(new DateTime(2026, 12, 8, 4, 0, 0, DateTimeKind.Utc));
        _sanitizer.Sanitize(Arg.Any<string>()).Returns(c => c.Arg<string>());
        _repo.GetEmailConnectionAsync(Arg.Any<CancellationToken>()).Returns(new EmailConnection { TenantId = 1, Host = "127.0.0.1", Port = 1025 });
        _repo.GetTenantSettingsAsync(Arg.Any<CancellationToken>()).Returns(new TenantSetting
        {
            TenantId = 1,
            CompanyName = "Pravion Technologies",
            Address = "Level 6, Orion Business Towers",
            HrName = "Neha Kulkarni",
            HrEmail = "hr@pravion.example"
        });
        _repo.GetJobByIdAsync(7, Arg.Any<CancellationToken>()).Returns(new Job
        {
            Id = 7,
            TenantId = 1,
            JobCode = "JOB0007",
            Title = "Senior .NET Developer",
            YearsExperienceText = "5-8 years",
            DescriptionText = "Build APIs"
        });
    }

    private InterviewService CreateSut() =>
        new(_repo, _renderer, _sanitizer, _oauth, _calendar, _encryption, _tenant, _audit, _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-INT-02")]
    [Trait("TestId", "TC-INT-05")]
    [Trait("Requirement", "FR-INT-03")]
    [Trait("Requirement", "FR-INT-05")]
    public async Task Should_CreateOneMeetEventForBatchUpdateStatusAndQueueEmails_When_SchedulingOnlineWithGoogleConnected()
    {
        // Arrange
        _repo.GetGoogleConnectionAsync(Arg.Any<CancellationToken>()).Returns(new GoogleConnection
        {
            TenantId = 1,
            AccountEmail = "hr@pravion.example",
            EncryptedRefreshToken = "v1:ref"
        });
        _encryption.Decrypt("v1:ref").Returns("ref-token");
        _oauth.RefreshAccessTokenAsync("ref-token", Arg.Any<CancellationToken>()).Returns("access-token");
        _calendar.CreateMeetEventAsync("access-token", Arg.Any<GoogleMeetEventRequest>(), Arg.Any<CancellationToken>())
            .Returns(new GoogleMeetCreationResult("evt-123", "https://meet.google.com/abc-defg-hij"));

        var candidates = new List<DomainApplication>
        {
            new() { Id = 1, JobId = 7, ApplicationCode = "APP-2026-0001", FullName = "Asha", Email = "asha@example.com", Status = ApplicationStatus.Shortlisted },
            new() { Id = 2, JobId = 7, ApplicationCode = "APP-2026-0002", FullName = "Ravi", Email = "ravi@example.com", Status = ApplicationStatus.Shortlisted }
        };
        _repo.GetApplicationsByIdsForJobAsync(7, Arg.Any<IReadOnlyList<long>>(), Arg.Any<CancellationToken>()).Returns(candidates);

        var sut = CreateSut();

        // Act
        var result = await sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest(
                [1, 2],
                InterviewMode.Online,
                "2026-12-12",
                "11:00",
                "11:45",
                null,
                null,
                "Interview: {{job_title}} ({{job_id}})",
                "<p>{{candidate_name}} at {{interview_date}} {{interview_time}} ({{interview_mode}}): {{interview_location}}</p>"),
            "hr@pravion.example",
            "127.0.0.1");

        // Assert
        await _calendar.Received(1).CreateMeetEventAsync("access-token", Arg.Any<GoogleMeetEventRequest>(), Arg.Any<CancellationToken>());
        result.MeetingLink.Should().Be("https://meet.google.com/abc-defg-hij");
        result.GoogleEventId.Should().Be("evt-123");
        result.EmailsQueued.Should().Be(2);
        candidates.Should().OnlyContain(c => c.Status == ApplicationStatus.InterviewScheduled);
        await _repo.Received(1).AddOutboxAsync(
            Arg.Is<IEnumerable<EmailOutbox>>(rows =>
                rows.Count() == 2 &&
                rows.All(r => r.BodyHtml.Contains("12-12-2026")
                           && r.BodyHtml.Contains("11:00 AM to 11:45 AM IST")
                           && r.BodyHtml.Contains("https://meet.google.com/abc-defg-hij"))),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-INT-03")]
    [Trait("Requirement", "FR-INT-03")]
    public async Task Should_Return409GoogleNotConnectedUnlessManualLinkProvided_When_SchedulingOnlineWithoutGoogle()
    {
        _repo.GetGoogleConnectionAsync(Arg.Any<CancellationToken>()).Returns((GoogleConnection?)null);
        var candidates = new List<DomainApplication>
        {
            new() { Id = 1, JobId = 7, ApplicationCode = "APP-2026-0001", FullName = "Asha", Email = "asha@example.com", Status = ApplicationStatus.Shortlisted }
        };
        _repo.GetApplicationsByIdsForJobAsync(7, Arg.Any<IReadOnlyList<long>>(), Arg.Any<CancellationToken>()).Returns(candidates);

        var sut = CreateSut();

        // Without manual link -> 409 GOOGLE_NOT_CONNECTED
        var actFail = () => sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest([1], InterviewMode.Online, "2026-12-12", "11:00", "11:45", null, null, "Sub", "<p>{{interview_link}}</p>"),
            "1",
            "127.0.0.1");
        var ex = await actFail.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(409);
        ex.Which.Code.Should().Be("GOOGLE_NOT_CONNECTED");

        // With manual link -> succeeds
        var ok = await sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest([1], InterviewMode.Online, "2026-12-12", "11:00", "11:45", null, "https://meet.google.com/manual-link", "Sub", "<p>{{interview_link}}</p>"),
            "1",
            "127.0.0.1");
        ok.MeetingLink.Should().Be("https://meet.google.com/manual-link");
        ok.GoogleEventId.Should().BeNull();
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-INT-04")]
    [Trait("TestId", "TC-INT-06")]
    [Trait("TestId", "TC-INT-08")]
    [Trait("Requirement", "FR-INT-02")]
    [Trait("Requirement", "FR-INT-06")]
    public async Task Should_UseAddressOnOfflineRejectAppliedAndAllowReschedule_When_Scheduling()
    {
        var applied = new DomainApplication { Id = 9, JobId = 7, FullName = "Applied", Email = "a@b.com", Status = ApplicationStatus.Applied };
        var scheduled = new DomainApplication { Id = 10, JobId = 7, ApplicationCode = "APP-2026-0010", FullName = "Riya", Email = "riya@b.com", Status = ApplicationStatus.InterviewScheduled };

        _repo.GetApplicationsByIdsForJobAsync(7, Arg.Is<IReadOnlyList<long>>(x => x.Contains(9)), Arg.Any<CancellationToken>())
            .Returns([applied]);
        _repo.GetApplicationsByIdsForJobAsync(7, Arg.Is<IReadOnlyList<long>>(x => x.Contains(10) && x.Count == 1), Arg.Any<CancellationToken>())
            .Returns([scheduled]);

        var sut = CreateSut();

        // Applied candidate -> 409 INVALID_TRANSITION
        var actApplied = () => sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest([9], InterviewMode.Offline, "2026-12-12", "11:00", "11:45", null, null, "Interview", "<p>{{interview_address}}</p>"),
            "1",
            "127.0.0.1");
        (await actApplied.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(409);

        // Reschedule offline using default company address -> keeps InterviewScheduled
        var resched = await sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest([10], InterviewMode.Offline, "2026-12-13", "15:00", "16:00", null, null, "Rescheduled", "<p>{{interview_location}}</p>"),
            "1",
            "127.0.0.1");

        resched.Address.Should().Be("Level 6, Orion Business Towers");
        scheduled.Status.Should().Be(ApplicationStatus.InterviewScheduled);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-INT-04")]
    [Trait("Requirement", "FR-INT-07")]
    public async Task Should_PreviewInterviewListScheduleAndSurfaceGoogleCalendarFailure_When_Called()
    {
        var app = new DomainApplication
        {
            Id = 1,
            JobId = 7,
            ApplicationCode = "APP-2026-0001",
            FullName = "Asha",
            Email = "asha@example.com",
            Status = ApplicationStatus.Shortlisted
        };
        _repo.GetApplicationByIdAsync(1, Arg.Any<CancellationToken>()).Returns(app);
        _repo.GetApplicationsByIdsForJobAsync(7, Arg.Any<IReadOnlyList<long>>(), Arg.Any<CancellationToken>()).Returns([app]);
        _repo.GetGoogleConnectionAsync(Arg.Any<CancellationToken>()).Returns(new GoogleConnection
        {
            TenantId = 1,
            AccountEmail = "hr@pravion.example",
            EncryptedRefreshToken = "v1:ref"
        });
        _encryption.Decrypt("v1:ref").Returns("ref");
        _oauth.RefreshAccessTokenAsync("ref", Arg.Any<CancellationToken>()).Returns("acc");
        _calendar.CreateMeetEventAsync("acc", Arg.Any<GoogleMeetEventRequest>(), Arg.Any<CancellationToken>())
            .Returns<GoogleMeetCreationResult>(_ => throw new InvalidOperationException("Calendar quota exceeded"));
        _repo.ListInterviewScheduleAsync(Arg.Any<CancellationToken>()).Returns([]);

        var sut = CreateSut();

        var preview = await sut.PreviewInterviewEmailAsync(
            7,
            new PreviewInterviewEmailRequest(1, InterviewMode.Offline, "2026-12-12", "14:00", "15:00", null, null, "Sub {{job_id}}", "<p>{{interview_time}} at {{interview_location}}</p>"));
        var schedule = await sut.ListScheduleAsync();
        var actCalFail = () => sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest([1], InterviewMode.Online, "2026-12-12", "14:00", "15:00", null, null, "Sub", "<p>{{interview_link}}</p>"),
            "1",
            "127.0.0.1");

        preview.Subject.Should().Be("Sub JOB0007");
        preview.BodyHtml.Should().Contain("02:00 PM to 03:00 PM IST");
        preview.BodyHtml.Should().Contain("Level 6, Orion Business Towers");
        schedule.Should().BeEmpty();
        var ex = await actCalFail.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(409);
        ex.Which.Code.Should().Be("GOOGLE_CALENDAR_ERROR");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-INT-01")]
    [Trait("Requirement", "FR-INT-01")]
    [Trait("Requirement", "FR-INT-02")]
    public async Task Should_ValidateMailboxUnknownTokensDatesAndOfflineAddress_When_Scheduling()
    {
        var sut = CreateSut();

        // Unknown token
        var actTok = () => sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest([1], InterviewMode.Offline, "2026-12-12", "11:00", "11:45", "Addr", null, "Sub {{foo}}", "<p>Hi</p>"),
            "1",
            "127.0.0.1");
        (await actTok.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("UNKNOWN_PLACEHOLDER");

        // Bad date / time
        var actDate = () => sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest([1], InterviewMode.Offline, "not-a-date", "11:00", "11:45", "Addr", null, "Sub", "<p>Hi</p>"),
            "1",
            "127.0.0.1");
        (await actDate.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(400);

        var actTime = () => sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest([1], InterviewMode.Offline, "2026-12-12", "bad", "11:45", "Addr", null, "Sub", "<p>Hi</p>"),
            "1",
            "127.0.0.1");
        (await actTime.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(400);

        // Missing mailbox -> 409 EMAIL_NOT_CONFIGURED
        _repo.GetEmailConnectionAsync(Arg.Any<CancellationToken>()).Returns((EmailConnection?)null);
        var actNoMail = () => sut.ScheduleInterviewAsync(
            7,
            new ScheduleInterviewRequest([1], InterviewMode.Offline, "2026-12-12", "11:00", "11:45", "Addr", null, "Sub", "<p>Hi</p>"),
            "1",
            "127.0.0.1");
        (await actNoMail.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("EMAIL_NOT_CONFIGURED");
    }
}
