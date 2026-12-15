using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.IntegrationTests.PlatformPosting;

public sealed class PlatformPostingIntegrationTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;

    public PlatformPostingIntegrationTests(PlatformWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        _factory.Clock.UtcNow = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-PLT-02")]
    [Trait("TestId", "TC-PLT-03")]
    public async Task Should_CreatePlatformPostsMarkPostedAndReportHealthQueue_When_Confirmed()
    {
        long jobId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();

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
                PlatformsJson = "[\"CAREER_PAGE\",\"LINKEDIN\",\"NAUKRI\"]",
                Status = JobStatus.DRAFT,
                UpdatedAt = _factory.Clock.UtcNow
            };
            db.Jobs.Add(job);
            await db.SaveChangesAsync();
            jobId = job.Id;
        }

        var client = _factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "hr@pravion.example", password = "PravionPass!123" });
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var csrfCookie = loginResp.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith("platform.csrf=", StringComparison.Ordinal))
            .Split(';')[0]["platform.csrf=".Length..];
        client.DefaultRequestHeaders.Add("x-csrf-token", csrfCookie);

        (await client.PostAsync($"/api/v1/admin/jobs/{jobId}/confirm", null)).StatusCode.Should().Be(HttpStatusCode.OK);

        var postsResp = await client.GetAsync($"/api/v1/admin/jobs/{jobId}/platform-posts");
        postsResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var markResp = await client.PostAsJsonAsync(
            $"/api/v1/admin/jobs/{jobId}/platform-posts/LINKEDIN/mark-posted",
            new { externalUrl = "https://www.linkedin.com/jobs/view/999" });
        markResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var healthResp = await client.GetAsync("/health");
        healthResp.StatusCode.Should().Be(HttpStatusCode.OK);
        using var healthDoc = JsonDocument.Parse(await healthResp.Content.ReadAsStringAsync());
        healthDoc.RootElement.GetProperty("database").GetString().Should().Be("Healthy");
        healthDoc.RootElement.GetProperty("queue").GetString().Should().Be("Ready");
    }
}
