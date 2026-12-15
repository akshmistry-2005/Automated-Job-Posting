using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Infrastructure.Persistence;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Api.IntegrationTests.Evaluation;

public sealed class EvaluationAndOnboardingIntegrationTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;

    public EvaluationAndOnboardingIntegrationTests(PlatformWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        _factory.Clock.UtcNow = new DateTime(2026, 12, 8, 4, 0, 0, DateTimeKind.Utc);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-EVA-02")]
    [Trait("TestId", "TC-ONB-04")]
    [Trait("TestId", "TC-ONB-05")]
    public async Task Should_HireSendOfferUploadVerifyAndCompleteOnboarding_When_ExecutedEndToEnd()
    {
        long appId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
            var enc = scope.ServiceProvider.GetRequiredService<ISecretEncryptionService>();

            var tenant = new Tenant { Slug = "pravion", Name = "Pravion", IsActive = true, JobIdPadWidth = 4 };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();

            db.TenantSettings.Add(new TenantSetting
            {
                TenantId = tenant.Id,
                CompanyName = "Pravion",
                Address = "Ahmedabad",
                ContactEmail = "careers@pravion.example",
                HrName = "Neha",
                HrEmail = "hr@pravion.example",
                CareerSiteBaseUrl = "http://localhost:4000"
            });
            db.Users.Add(new User
            {
                TenantId = tenant.Id,
                Email = "hr@pravion.example",
                FullName = "Neha",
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
                FromName = "Pravion",
                FromAddress = "careers@pravion.example"
            });
            var job = new Job
            {
                TenantId = tenant.Id,
                JobCode = "JOB0001",
                Title = "Senior .NET Developer",
                Designation = "Dev",
                Department = "Eng",
                Location = "Ahmedabad",
                YearsExperienceText = "5-8 years",
                Vacancies = 1,
                PostingDate = new DateOnly(2026, 12, 4),
                SkillsJson = "[\".NET\"]",
                DescriptionHtml = "<p>Build</p>",
                DescriptionText = "Build",
                PlatformsJson = "[\"CAREER_PAGE\"]",
                Status = JobStatus.OPEN,
                UpdatedAt = _factory.Clock.UtcNow
            };
            db.Jobs.Add(job);
            await db.SaveChangesAsync();

            var app = new DomainApplication
            {
                TenantId = tenant.Id,
                JobId = job.Id,
                ApplicationCode = "APP-2026-0001",
                FullName = "Asha",
                Email = "asha@example.com",
                EmailNormalized = "asha@example.com",
                TotalExperienceYears = 4,
                SkillsText = ".NET",
                ResumeFileId = 1,
                CoverLetterFileId = 2,
                ConsentAcceptedAt = _factory.Clock.UtcNow,
                Status = ApplicationStatus.InterviewScheduled,
                CreatedAt = _factory.Clock.UtcNow
            };
            db.Applications.Add(app);
            await db.SaveChangesAsync();
            appId = app.Id;
        }

        var client = _factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "hr@pravion.example", password = "PravionPass!123" });
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var csrfCookie = loginResp.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith("platform.csrf=", StringComparison.Ordinal))
            .Split(';')[0]["platform.csrf=".Length..];
        client.DefaultRequestHeaders.Add("x-csrf-token", csrfCookie);

        // Hire
        var hireResp = await client.PostAsJsonAsync($"/api/v1/admin/applications/{appId}/hire", new
        {
            joiningDate = "2027-01-04",
            subject = "Offer: {{job_title}}",
            bodyHtml = "<p>Dear {{candidate_name}}, joining {{joining_date}}</p>"
        });
        hireResp.StatusCode.Should().Be(HttpStatusCode.OK);
        using var hireJson = JsonDocument.Parse(await hireResp.Content.ReadAsStringAsync());
        var caseId = hireJson.RootElement.GetProperty("onboardingCaseId").GetInt64();

        // Reject without remark -> 400
        var badReject = await client.PutAsJsonAsync($"/api/v1/admin/onboarding/{caseId}/documents/ID_PROOF/status", new { status = "Rejected", remark = "" });
        badReject.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Reject with remark, then upload PDF -> sets back to Pending
        (await client.PutAsJsonAsync($"/api/v1/admin/onboarding/{caseId}/documents/ID_PROOF/status", new { status = "Rejected", remark = "Blurry" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        using var form = new MultipartFormDataContent();
        var pdf = new ByteArrayContent("%PDF-1.7\nValid"u8.ToArray());
        pdf.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        form.Add(pdf, "file", "id.pdf");
        (await client.PostAsync($"/api/v1/admin/onboarding/{caseId}/documents/ID_PROOF/files", form))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify all 3 & complete
        await client.PutAsJsonAsync($"/api/v1/admin/onboarding/{caseId}/documents/ID_PROOF/status", new { status = "Verified", remark = "OK" });
        await client.PutAsJsonAsync($"/api/v1/admin/onboarding/{caseId}/documents/EDUCATION/status", new { status = "Verified", remark = "OK" });
        await client.PutAsJsonAsync($"/api/v1/admin/onboarding/{caseId}/documents/PREV_EMPLOYMENT/status", new { status = "NotApplicable", remark = "Fresher" });

        (await client.PostAsync($"/api/v1/admin/onboarding/{caseId}/complete", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
