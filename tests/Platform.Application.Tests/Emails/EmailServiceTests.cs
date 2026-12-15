using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Emails;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Tests.Emails;

public sealed class EmailServiceTests
{
    private readonly IEmailRepository _repo = Substitute.For<IEmailRepository>();
    private readonly ITemplateRenderer _renderer = new TemplateRenderer();
    private readonly IHtmlSanitizerService _sanitizer = Substitute.For<IHtmlSanitizerService>();
    private readonly ISecretEncryptionService _encryption = Substitute.For<ISecretEncryptionService>();
    private readonly IEmailSender _sender = Substitute.For<IEmailSender>();
    private readonly ITenantContext _tenantContext = Substitute.For<ITenantContext>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    public EmailServiceTests()
    {
        _tenantContext.TenantId.Returns(1L);
        _clock.UtcNow.Returns(new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc));
        _sanitizer.Sanitize(Arg.Any<string>()).Returns(call => call.Arg<string>());
        _sanitizer.ToPlainText(Arg.Any<string>()).Returns(call => call.Arg<string>());
    }

    private EmailService CreateSut() =>
        new(_repo, _renderer, _sanitizer, _encryption, _sender, _tenantContext, _audit, _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-02")]
    [Trait("Requirement", "FR-TPL-03")]
    public async Task Should_RejectSavingTemplateWithUnknownTokenAndNameIt_When_UpdatingTemplate()
    {
        // Arrange
        var sut = CreateSut();
        var req = new UpdateEmailTemplateRequest("Shortlist", "Subject {{job_title}}", "<p>Hi {{foo}}</p>");

        // Act
        var act = () => sut.UpdateTemplateAsync(EmailTemplateType.Shortlist, req, "1", "127.0.0.1");

        // Assert
        var ex = await act.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(400);
        ex.Which.Message.Should().Contain("foo");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-08")]
    [Trait("Requirement", "FR-SHL-03")]
    public async Task Should_Return409EmailNotConfigured_When_SendingShortlistEmailWithoutMailbox()
    {
        // Arrange
        _repo.GetEmailConnectionAsync(Arg.Any<CancellationToken>()).Returns((EmailConnection?)null);
        var sut = CreateSut();

        // Act
        var act = () => sut.SendShortlistEmailsAsync(
            1,
            new SendShortlistEmailRequest([10], "Shortlisted", "<p>Hi {{candidate_name}}</p>"),
            "1",
            "127.0.0.1");

        // Assert
        var ex = await act.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(409);
        ex.Which.Code.Should().Be("EMAIL_NOT_CONFIGURED");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-04")]
    [Trait("TestId", "TC-EML-13")]
    [Trait("Requirement", "FR-SHL-02")]
    [Trait("Requirement", "FR-SHL-06")]
    public async Task Should_CreatePersonalisedOutboxRowsAndLeaveStatusUnchanged_When_SendingShortlistEmails()
    {
        // Arrange
        _repo.GetEmailConnectionAsync(Arg.Any<CancellationToken>()).Returns(new EmailConnection { Host = "smtp.local", Port = 1025 });
        _repo.GetTenantSettingsAsync(Arg.Any<CancellationToken>()).Returns(new TenantSetting
        {
            CompanyName = "Pravion Technologies",
            Address = "Ahmedabad",
            ContactEmail = "careers@pravion.example",
            HrName = "Neha Kulkarni",
            HrEmail = "hr@pravion.example"
        });
        _repo.GetJobByIdAsync(5, Arg.Any<CancellationToken>()).Returns(new Job
        {
            Id = 5,
            JobCode = "JOB0005",
            Title = "Senior .NET Dev",
            YearsExperienceText = "3-5 years",
            DescriptionText = "Build APIs"
        });

        var candidates = new List<DomainApplication>
        {
            new() { Id = 1, JobId = 5, ApplicationCode = "APP-2026-0001", FullName = "Asha", Email = "asha@example.com", Status = ApplicationStatus.Shortlisted },
            new() { Id = 2, JobId = 5, ApplicationCode = "APP-2026-0002", FullName = "Ravi", Email = "ravi@example.com", Status = ApplicationStatus.Shortlisted },
            new() { Id = 3, JobId = 5, ApplicationCode = "APP-2026-0003", FullName = "Meera", Email = "meera@example.com", Status = ApplicationStatus.Shortlisted }
        };
        _repo.GetApplicationsByIdsForJobAsync(5, Arg.Any<IReadOnlyList<long>>(), Arg.Any<CancellationToken>())
            .Returns(candidates);

        var sut = CreateSut();

        // Act
        var rows = await sut.SendShortlistEmailsAsync(
            5,
            new SendShortlistEmailRequest([1, 2, 3], "Shortlisted for {{job_id}}", "<p>Hi {{candidate_name}}</p>"),
            "1",
            "127.0.0.1");

        // Assert
        rows.Should().HaveCount(3);
        rows.Select(r => r.Status).Should().OnlyContain(s => s == EmailOutboxStatus.Queued);
        candidates.Should().OnlyContain(c => c.Status == ApplicationStatus.Shortlisted);
        await _repo.Received(1).AddOutboxAsync(
            Arg.Is<IEnumerable<EmailOutbox>>(list => list.Count() == 3),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-07")]
    [Trait("Requirement", "FR-SHL-05")]
    public async Task Should_RequeueOnlyFailedRow_When_RetryingOutboxRow()
    {
        // Arrange
        var failedRow = new EmailOutbox { Id = 7, TenantId = 1, Status = EmailOutboxStatus.Failed, Attempts = 3, LastError = "Timeout" };
        var sentRow = new EmailOutbox { Id = 8, TenantId = 1, Status = EmailOutboxStatus.Sent, Attempts = 1 };
        _repo.GetOutboxByIdAsync(7, Arg.Any<CancellationToken>()).Returns(failedRow);
        _repo.GetOutboxByIdAsync(8, Arg.Any<CancellationToken>()).Returns(sentRow);

        var sut = CreateSut();

        // Act
        var retried = await sut.RetryEmailAsync(7, "1", "127.0.0.1");
        var actSent = () => sut.RetryEmailAsync(8, "1", "127.0.0.1");

        // Assert
        retried.Status.Should().Be(EmailOutboxStatus.Queued);
        failedRow.Attempts.Should().Be(0);
        failedRow.LastError.Should().BeNull();
        (await actSent.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(409);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-10")]
    [Trait("Requirement", "FR-SET-02")]
    [Trait("Requirement", "NFR-SEC-02")]
    public async Task Should_EncryptPasswordPreserveWhenBlankAndTestSmtp_When_ManagingConnection()
    {
        // Arrange
        _encryption.Encrypt("app-secret").Returns("v1:enc-app-secret");
        _encryption.Decrypt("v1:enc-app-secret").Returns("app-secret");
        _repo.GetTenantSettingsAsync(Arg.Any<CancellationToken>()).Returns(new TenantSetting
        {
            CompanyName = "Pravion",
            HrEmail = "hr@pravion.example"
        });

        EmailConnection? stored = null;
        _repo.GetEmailConnectionAsync(Arg.Any<CancellationToken>()).Returns(_ => stored);
        _repo.When(r => r.UpsertEmailConnectionAsync(Arg.Any<EmailConnection>(), Arg.Any<CancellationToken>()))
            .Do(c => stored = c.Arg<EmailConnection>());

        var sut = CreateSut();

        // Act: Save initial password, then update leaving password null -> preserves encrypted password
        var first = await sut.SaveEmailConnectionAsync(
            new UpsertEmailConnectionRequest("smtp.gmail.com", 587, SmtpSecurityMode.STARTTLS, "hr@pravion.example", "app-secret", "Pravion HR", "hr@pravion.example"),
            "1",
            "127.0.0.1");

        var updated = await sut.SaveEmailConnectionAsync(
            new UpsertEmailConnectionRequest("smtp.gmail.com", 587, SmtpSecurityMode.STARTTLS, "hr@pravion.example", null, "Pravion HR", "hr@pravion.example"),
            "1",
            "127.0.0.1");

        var testResult = await sut.SendTestEmailAsync("1", "127.0.0.1");
        var checklist = await sut.GetChecklistAsync();

        // Assert
        first.HasPassword.Should().BeTrue();
        updated.HasPassword.Should().BeTrue();
        stored!.EncryptedPassword.Should().Be("v1:enc-app-secret");
        testResult.Ok.Should().BeTrue();
        checklist.EmailConfigured.Should().BeTrue();
        await _sender.Received(1).SendAsync(
            Arg.Is<EmailSmtpSettings>(s => s.Password == "app-secret"),
            "hr@pravion.example",
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-APP-08")]
    [Trait("Requirement", "FR-APP-10")]
    [Trait("Requirement", "FR-TPL-02")]
    public async Task Should_EnqueueConfirmationAndPreviewWithSample_When_AppliedOrPreviewed()
    {
        // Arrange
        _repo.GetEmailConnectionForTenantAsync(1L, Arg.Any<CancellationToken>()).Returns(new EmailConnection { TenantId = 1, Host = "127.0.0.1", Port = 1025 });
        _repo.GetTenantSettingsForTenantAsync(1L, Arg.Any<CancellationToken>()).Returns(new TenantSetting
        {
            TenantId = 1,
            CompanyName = "Pravion",
            HrName = "Neha",
            HrEmail = "hr@pravion.example",
            Address = "Ahmedabad"
        });
        _repo.GetTenantSettingsAsync(Arg.Any<CancellationToken>()).Returns(new TenantSetting
        {
            TenantId = 1,
            CompanyName = "Pravion",
            HrName = "Neha",
            HrEmail = "hr@pravion.example",
            Address = "Ahmedabad"
        });

        var sut = CreateSut();
        var job = new Job { Id = 7, TenantId = 1, JobCode = "JOB0007", Title = ".NET Engineer", YearsExperienceText = "4 yrs", DescriptionText = "Build APIs" };
        var app = new DomainApplication { Id = 12, TenantId = 1, JobId = 7, ApplicationCode = "APP-2026-0012", FullName = "Riya", Email = "riya@example.com" };

        // Act
        await sut.EnqueueApplicantConfirmationAsync(app, job);
        var preview = await sut.PreviewTemplateWithSampleAsync(EmailTemplateType.Shortlist);

        // Assert
        await _repo.Received(1).AddOutboxAsync(
            Arg.Is<IEnumerable<EmailOutbox>>(rows => rows.Any(r =>
                r.EmailType == EmailTemplateType.ApplicantConfirmation &&
                r.Subject.Contains("JOB0007") &&
                r.BodyHtml.Contains("APP-2026-0012"))),
            Arg.Any<CancellationToken>());
        preview.Subject.Should().Contain("JOB0001");
        preview.BodyHtml.Should().Contain("Riya Patel");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-01")]
    [Trait("Requirement", "FR-TPL-01")]
    [Trait("Requirement", "FR-SHL-04")]
    public async Task Should_ManageTemplatesPreviewShortlistListLogAndHandleSmtpFailure_When_Invoked()
    {
        // Arrange
        _repo.GetEmailConnectionAsync(Arg.Any<CancellationToken>()).Returns(
            (EmailConnection?)null,
            new EmailConnection
            {
                Id = 3,
                TenantId = 1,
                Host = "smtp.local",
                Port = 1025,
                Security = SmtpSecurityMode.NONE,
                Username = "",
                EncryptedPassword = "",
                FromName = "Pravion",
                FromAddress = "careers@pravion.example"
            });

        _repo.GetTenantSettingsAsync(Arg.Any<CancellationToken>()).Returns(new TenantSetting
        {
            TenantId = 1,
            CompanyName = "Pravion Technologies",
            HrName = "Neha Kulkarni",
            HrEmail = "hr@pravion.example",
            Address = "Ahmedabad"
        });
        _repo.GetJobByIdAsync(5, Arg.Any<CancellationToken>()).Returns(new Job
        {
            Id = 5,
            TenantId = 1,
            JobCode = "JOB0005",
            Title = ".NET Lead",
            Location = "Ahmedabad",
            YearsExperienceText = "5-8 years",
            DescriptionText = "Lead team"
        });
        _repo.GetApplicationByIdAsync(10, Arg.Any<CancellationToken>()).Returns(new DomainApplication
        {
            Id = 10,
            TenantId = 1,
            JobId = 5,
            ApplicationCode = "APP-2026-0010",
            FullName = "Karan",
            Email = "karan@example.com",
            Status = ApplicationStatus.Shortlisted
        });
        var now = _clock.UtcNow;
        _repo.ListOutboxAsync(Arg.Any<CancellationToken>()).Returns([
            new EmailOutbox
            {
                Id = 9,
                TenantId = 1,
                EmailType = EmailTemplateType.Shortlist,
                ApplicationId = 10,
                ToEmail = "karan@example.com",
                Subject = "Shortlisted",
                Status = EmailOutboxStatus.Sent,
                Attempts = 1,
                QueuedAt = now,
                SentAt = now
            }
        ]);
        _sender.SendAsync(Arg.Any<EmailSmtpSettings>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException(new InvalidOperationException("SMTP refused")));

        var sut = CreateSut();

        // Act
        var emptyConn = await sut.GetEmailConnectionAsync();
        var placeholders = sut.GetPlaceholders();
        var templates = await sut.ListTemplatesAsync();
        var shortlistTpl = await sut.GetTemplateAsync(EmailTemplateType.Shortlist);
        var updatedTpl = await sut.UpdateTemplateAsync(
            EmailTemplateType.Shortlist,
            new UpdateEmailTemplateRequest("Shortlist Custom", "Shortlisted {{job_id}}", "<p>Hi {{candidate_name}}</p>"),
            "1",
            "127.0.0.1");
        var bulkPreview = await sut.PreviewShortlistEmailAsync(
            5,
            new PreviewBulkEmailRequest(10, "Hi {{candidate_name}} — {{job_title}}", "<p>Ref: {{application_reference}}</p>"));
        var testFail = await sut.SendTestEmailAsync("1", "127.0.0.1");
        var logs = await sut.ListEmailLogAsync();
        var actInvalidConn = () => sut.SaveEmailConnectionAsync(
            new UpsertEmailConnectionRequest("", 0, SmtpSecurityMode.STARTTLS, "", null, "", "bad"),
            "1",
            "127.0.0.1");

        // Assert
        emptyConn.Configured.Should().BeFalse();
        placeholders.Should().HaveCount(16);
        templates.Should().HaveCount(4);
        shortlistTpl.TemplateType.Should().Be(EmailTemplateType.Shortlist);
        updatedTpl.Name.Should().Be("Shortlist Custom");
        bulkPreview.Subject.Should().Be("Hi Karan — .NET Lead");
        bulkPreview.BodyHtml.Should().Contain("APP-2026-0010");
        testFail.Ok.Should().BeFalse();
        testFail.Error.Should().Contain("SMTP refused");
        logs.Should().ContainSingle(l => l.ToEmail == "karan@example.com");
        (await actInvalidConn.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(400);
    }
}
