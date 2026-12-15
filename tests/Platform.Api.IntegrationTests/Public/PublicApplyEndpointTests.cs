using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.IntegrationTests.Public;

public sealed class PublicApplyEndpointTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;

    public PublicApplyEndpointTests(PlatformWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        _factory.Clock.UtcNow = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);
        await SeedAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();

        var pravion = new Tenant { Slug = "pravion", Name = "Pravion Technologies", IsActive = true, JobIdPadWidth = 4 };
        db.Tenants.Add(pravion);
        await db.SaveChangesAsync();

        db.Jobs.AddRange(
            new Job
            {
                TenantId = pravion.Id, JobCode = "JOB0001", Title = "Senior .NET Developer",
                Designation = "Manager", Department = "Engineering", Location = "Ahmedabad",
                YearsExperienceText = "5-8 years", Vacancies = 2, PostingDate = new DateOnly(2026, 12, 4),
                SkillsJson = "[\".NET\"]", DescriptionHtml = "<p>Build</p>", DescriptionText = "Build",
                PlatformsJson = "[\"CAREER_PAGE\"]", Status = JobStatus.OPEN, UpdatedAt = _factory.Clock.UtcNow
            },
            new Job
            {
                TenantId = pravion.Id, JobCode = "JOB0002", Title = "Closed Role",
                Designation = "QA", Department = "QA", Location = "Vadodara",
                YearsExperienceText = "2-4 years", Vacancies = 1, PostingDate = new DateOnly(2026, 12, 1),
                SkillsJson = "[\"Playwright\"]", DescriptionHtml = "<p>Closed</p>", DescriptionText = "Closed",
                PlatformsJson = "[\"CAREER_PAGE\"]", Status = JobStatus.CLOSED, UpdatedAt = _factory.Clock.UtcNow
            });

        await db.SaveChangesAsync();
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-API-06")]
    [Trait("TestId", "TC-API-07")]
    [Trait("TestId", "TC-API-08")]
    [Trait("TestId", "TC-API-12")]
    public async Task Should_AcceptValidApplyAndRejectDuplicateOrClosed_When_PostingApplications()
    {
        // Arrange
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-tenant-slug", "pravion");

        // Valid apply with utm_source=linkedin
        using var form1 = BuildApplyForm("Riya@Example.com", "4", "linkedin");
        var res1 = await client.PostAsync("/api/v1/public/jobs/JOB0001/applications", form1);
        res1.StatusCode.Should().Be(HttpStatusCode.Created);
        using var doc1 = JsonDocument.Parse(await res1.Content.ReadAsStringAsync());
        doc1.RootElement.GetProperty("applicationReference").GetString().Should().Be("APP-2026-0001");

        // Duplicate case-insensitive email
        using var formDup = BuildApplyForm("riya@example.com", "4", "linkedin");
        var resDup = await client.PostAsync("/api/v1/public/jobs/JOB0001/applications", formDup);
        resDup.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var docDup = JsonDocument.Parse(await resDup.Content.ReadAsStringAsync());
        docDup.RootElement.GetProperty("error").GetProperty("code").GetString().Should().Be("DUPLICATE_APPLICATION");

        // Closed job
        using var formClosed = BuildApplyForm("other@example.com", "4", "");
        var resClosed = await client.PostAsync("/api/v1/public/jobs/JOB0002/applications", formClosed);
        resClosed.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var docClosed = JsonDocument.Parse(await resClosed.Content.ReadAsStringAsync());
        docClosed.RootElement.GetProperty("error").GetProperty("code").GetString().Should().Be("JOB_CLOSED");
    }

    private static MultipartFormDataContent BuildApplyForm(string email, string experienceYears, string utmSource)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent("Riya Patel"), "fullName");
        form.Add(new StringContent(email), "email");
        form.Add(new StringContent(experienceYears), "totalExperienceYears");
        form.Add(new StringContent(".NET, MySQL"), "skills");
        form.Add(new StringContent("true"), "consentAccepted");
        if (!string.IsNullOrEmpty(utmSource))
        {
            form.Add(new StringContent(utmSource), "utmSource");
        }

        byte[] pdfBytes = "%PDF-1.7\nSample"u8.ToArray();
        var resume = new ByteArrayContent(pdfBytes);
        resume.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        form.Add(resume, "resume", "resume.pdf");

        var cover = new ByteArrayContent(pdfBytes);
        cover.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        form.Add(cover, "coverLetter", "cover.pdf");

        return form;
    }
}
