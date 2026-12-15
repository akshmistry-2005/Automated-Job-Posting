using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Infrastructure.Email;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.IntegrationTests.Emails;

public sealed class EmailOutboxIntegrationTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;

    public EmailOutboxIntegrationTests(PlatformWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        _factory.Clock.UtcNow = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-EML-05")]
    [Trait("TestId", "TC-EML-06")]
    [Trait("TestId", "TC-EML-12")]
    [Trait("TestId", "TC-APP-08")]
    public async Task Should_EnqueueConfirmationRetryThreeTimesAndNeverSendTwice_When_ProcessingOutbox()
    {
        // Arrange: seed tenant + job + email connection
        long tenantId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
            var enc = scope.ServiceProvider.GetRequiredService<ISecretEncryptionService>();

            var tenant = new Tenant { Slug = "pravion", Name = "Pravion Technologies", IsActive = true, JobIdPadWidth = 4 };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();
            tenantId = tenant.Id;

            db.TenantSettings.Add(new TenantSetting
            {
                TenantId = tenant.Id,
                CompanyName = "Pravion Technologies",
                Address = "Ahmedabad",
                ContactEmail = "careers@pravion.example",
                HrName = "Neha Kulkarni",
                HrEmail = "hr@pravion.example",
                CareerSiteBaseUrl = "http://localhost:4000"
            });
            db.Users.Add(new User
            {
                TenantId = tenant.Id,
                Email = "hr@pravion.example",
                FullName = "Neha Kulkarni",
                PasswordHash = hasher.HashPassword("PravionPass!123"),
                IsActive = true
            });
            db.EmailConnections.Add(new EmailConnection
            {
                TenantId = tenant.Id,
                Host = "127.0.0.1",
                Port = 1025,
                Security = SmtpSecurityMode.NONE,
                Username = "",
                EncryptedPassword = enc.Encrypt(""),
                FromName = "Pravion Careers",
                FromAddress = "careers@pravion.example"
            });
            db.Jobs.Add(new Job
            {
                TenantId = tenant.Id,
                JobCode = "JOB0001",
                Title = "Senior .NET Developer",
                Designation = "Manager",
                Department = "Engineering",
                Location = "Ahmedabad",
                YearsExperienceText = "5-8 years",
                Vacancies = 2,
                PostingDate = new DateOnly(2026, 12, 4),
                SkillsJson = "[\".NET\"]",
                DescriptionHtml = "<p>Build</p>",
                DescriptionText = "Build",
                PlatformsJson = "[\"CAREER_PAGE\"]",
                Status = JobStatus.OPEN,
                UpdatedAt = _factory.Clock.UtcNow
            });
            await db.SaveChangesAsync();
        }

        // Act: Apply -> enqueues confirmation email (TC-APP-08)
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-tenant-slug", "pravion");
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("Riya Patel"), "fullName");
        form.Add(new StringContent("riya@example.com"), "email");
        form.Add(new StringContent("4"), "totalExperienceYears");
        form.Add(new StringContent(".NET"), "skills");
        form.Add(new StringContent("true"), "consentAccepted");
        var pdf = new ByteArrayContent("%PDF-1.7\nSample"u8.ToArray());
        pdf.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        form.Add(pdf, "resume", "resume.pdf");
        var pdf2 = new ByteArrayContent("%PDF-1.7\nSample"u8.ToArray());
        pdf2.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        form.Add(pdf2, "coverLetter", "cover.pdf");

        var applyRes = await client.PostAsync("/api/v1/public/jobs/JOB0001/applications", form);
        applyRes.StatusCode.Should().Be(HttpStatusCode.Created);

        using var checkScope = _factory.Services.CreateScope();
        var checkDb = checkScope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var outboxRows = await checkDb.EmailOutbox.IgnoreQueryFilters().Where(o => o.TenantId == tenantId).ToListAsync();
        outboxRows.Should().ContainSingle(o => o.EmailType == EmailTemplateType.ApplicantConfirmation && o.Subject.Contains("JOB0001") && o.BodyHtml.Contains("APP-2026-0001"));

        // Exercise OutboxEmailProcessor retry (3 attempts -> Failed) and idempotency skip on duplicate key
        var failingSender = new RecordingEmailSender { ShouldFail = true };
        using var procScope = _factory.Services.CreateScope();
        var procDb = procScope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var procEnc = procScope.ServiceProvider.GetRequiredService<ISecretEncryptionService>();
        var processor = new OutboxEmailProcessor(
            procDb,
            procEnc,
            failingSender,
            _factory.Clock,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<OutboxEmailProcessor>.Instance);

        await processor.ProcessBatchAsync(20, TimeSpan.Zero);
        _factory.Clock.UtcNow = _factory.Clock.UtcNow.AddMinutes(1);
        await processor.ProcessBatchAsync(20, TimeSpan.Zero);
        _factory.Clock.UtcNow = _factory.Clock.UtcNow.AddMinutes(1);
        await processor.ProcessBatchAsync(20, TimeSpan.Zero);

        var after3Failures = await procDb.EmailOutbox.IgnoreQueryFilters().FirstAsync(o => o.TenantId == tenantId);
        after3Failures.Status.Should().Be(EmailOutboxStatus.Failed);
        after3Failures.Attempts.Should().Be(3);

        // Retry with working sender and duplicate idempotency row -> never sends twice (TC-EML-12)
        failingSender.ShouldFail = false;
        failingSender.SentSubjects.Clear();
        after3Failures.Status = EmailOutboxStatus.Queued;
        after3Failures.Attempts = 0;
        after3Failures.NextAttemptAt = _factory.Clock.UtcNow;
        await procDb.SaveChangesAsync();

        await processor.ProcessBatchAsync(20, TimeSpan.Zero);
        await processor.ProcessBatchAsync(20, TimeSpan.Zero);
        failingSender.SentSubjects.Should().HaveCount(1);
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public bool ShouldFail { get; set; }
        public List<string> SentSubjects { get; } = [];

        public Task SendAsync(EmailSmtpSettings settings, string toEmail, string subject, string htmlBody, CancellationToken ct = default)
        {
            if (ShouldFail)
            {
                throw new InvalidOperationException("Simulated SMTP transient failure");
            }

            SentSubjects.Add(subject);
            return Task.CompletedTask;
        }
    }
}
