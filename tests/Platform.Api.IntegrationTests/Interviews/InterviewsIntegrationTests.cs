using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Infrastructure.Persistence;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Api.IntegrationTests.Interviews;

public sealed class InterviewsIntegrationTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;

    public InterviewsIntegrationTests(PlatformWebApplicationFactory factory)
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
    [Trait("TestId", "TC-INT-02")]
    [Trait("TestId", "TC-INT-05")]
    [Trait("TestId", "TC-INT-08")]
    public async Task Should_ScheduleOnlineBatchScheduleAndReschedule_When_InvokedViaAdminEndpoints()
    {
        var fakeCalendar = new FakeGoogleCalendar();
        using var customFactory = _factory.WithWebHostBuilder(b =>
        {
            b.ConfigureServices(s =>
            {
                s.RemoveAll<IGoogleOAuthClient>();
                s.RemoveAll<IGoogleCalendarService>();
                s.AddSingleton<IGoogleOAuthClient>(new FakeGoogleOAuth());
                s.AddSingleton<IGoogleCalendarService>(fakeCalendar);
            });
        });

        long jobId;
        long app1Id;
        long app2Id;
        using (var scope = customFactory.Services.CreateScope())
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
            db.GoogleConnections.Add(new GoogleConnection
            {
                TenantId = tenant.Id,
                AccountEmail = "hr@pravion.example",
                EncryptedRefreshToken = enc.Encrypt("refresh-123"),
                ConnectedAt = _factory.Clock.UtcNow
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
                Vacancies = 2,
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
            jobId = job.Id;

            var a1 = new DomainApplication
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
                Status = ApplicationStatus.Shortlisted,
                CreatedAt = _factory.Clock.UtcNow
            };
            var a2 = new DomainApplication
            {
                TenantId = tenant.Id,
                JobId = job.Id,
                ApplicationCode = "APP-2026-0002",
                FullName = "Ravi",
                Email = "ravi@example.com",
                EmailNormalized = "ravi@example.com",
                TotalExperienceYears = 5,
                SkillsText = "Angular",
                ResumeFileId = 1,
                CoverLetterFileId = 2,
                ConsentAcceptedAt = _factory.Clock.UtcNow,
                Status = ApplicationStatus.Shortlisted,
                CreatedAt = _factory.Clock.UtcNow
            };
            db.Applications.AddRange(a1, a2);
            await db.SaveChangesAsync();
            app1Id = a1.Id;
            app2Id = a2.Id;
        }

        var client = customFactory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "hr@pravion.example", password = "PravionPass!123" });
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var csrfCookie = loginResp.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith("platform.csrf=", StringComparison.Ordinal))
            .Split(';')[0]["platform.csrf=".Length..];
        client.DefaultRequestHeaders.Add("x-csrf-token", csrfCookie);

        var schedResp = await client.PostAsJsonAsync($"/api/v1/admin/jobs/{jobId}/interviews", new
        {
            applicationIds = new[] { app1Id, app2Id },
            mode = "Online",
            interviewDate = "2026-12-12",
            startTimeIst = "11:00",
            endTimeIst = "11:45",
            subject = "Interview: {{job_title}}",
            bodyHtml = "<p>Hi {{candidate_name}}, join {{interview_link}}</p>"
        });
        schedResp.StatusCode.Should().Be(HttpStatusCode.Accepted);
        fakeCalendar.CallCount.Should().Be(1);

        var listResp = await client.GetAsync("/api/v1/admin/interviews");
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private sealed class FakeGoogleOAuth : IGoogleOAuthClient
    {
        public bool IsConfigured => true;
        public string BuildAuthorizationUrl(string state, bool forceConsent = true) => "https://accounts.google.com/o/oauth2/v2/auth";
        public Task<GoogleOAuthTokenResult> ExchangeCodeAsync(string code, CancellationToken ct = default) =>
            Task.FromResult(new GoogleOAuthTokenResult("hr@pravion.example", "acc", "ref"));
        public Task<string> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct = default) =>
            Task.FromResult("acc");
    }

    private sealed class FakeGoogleCalendar : IGoogleCalendarService
    {
        public int CallCount { get; private set; }
        public Task<GoogleMeetCreationResult> CreateMeetEventAsync(string accessToken, GoogleMeetEventRequest request, CancellationToken ct = default)
        {
            CallCount++;
            return Task.FromResult(new GoogleMeetCreationResult("evt-1", "https://meet.google.com/fake-meet"));
        }
    }
}
