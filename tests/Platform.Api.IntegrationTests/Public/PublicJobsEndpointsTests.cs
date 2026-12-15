using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.IntegrationTests.Public;

public sealed class PublicJobsEndpointsTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;

    public PublicJobsEndpointsTests(PlatformWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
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

        db.TenantOrigins.Add(new TenantOrigin { TenantId = pravion.Id, Origin = "http://localhost:4000" });

        db.Jobs.AddRange(
            new Job
            {
                TenantId = pravion.Id, JobCode = "JOB0001", Title = "Senior .NET Developer",
                Designation = "Manager", Department = "Engineering", Location = "Ahmedabad",
                YearsExperienceText = "5-8 years", Vacancies = 2, PostingDate = new DateOnly(2026, 12, 4),
                SkillsJson = "[\".NET\",\"MySQL\"]", DescriptionHtml = "<p>Build services</p>",
                DescriptionText = "Build services", PlatformsJson = "[\"CAREER_PAGE\"]",
                Status = JobStatus.OPEN, ConfirmedAt = new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc)
            },
            new Job
            {
                TenantId = pravion.Id, JobCode = "JOB0002", Title = "Draft Role",
                Designation = "Dev", Department = "Engineering", Location = "Pune",
                YearsExperienceText = "2-4 years", Vacancies = 1, PostingDate = new DateOnly(2026, 12, 4),
                SkillsJson = "[\".NET\"]", DescriptionHtml = "<p>Draft</p>", DescriptionText = "Draft",
                PlatformsJson = "[\"CAREER_PAGE\"]", Status = JobStatus.DRAFT,
                UpdatedAt = new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc)
            },
            new Job
            {
                TenantId = pravion.Id, JobCode = "JOB0003", Title = "Closed Role",
                Designation = "QA", Department = "QA", Location = "Vadodara",
                YearsExperienceText = "2-4 years", Vacancies = 1, PostingDate = new DateOnly(2026, 12, 1),
                SkillsJson = "[\"Playwright\"]", DescriptionHtml = "<p>Closed</p>", DescriptionText = "Closed",
                PlatformsJson = "[\"CAREER_PAGE\"]", Status = JobStatus.CLOSED,
                ConfirmedAt = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc),
                ClosedAt = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc)
            });

        await db.SaveChangesAsync();
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-API-02")]
    [Trait("TestId", "TC-API-03")]
    [Trait("TestId", "TC-API-15")]
    [Trait("Requirement", "FR-API-02")]
    [Trait("Requirement", "FR-API-05")]
    public async Task Should_ReturnOnlyOpenCareerJobsAndCacheHeaders_When_GettingPublicJobs()
    {
        // Arrange
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-tenant-slug", "pravion");

        // Act
        var res = await client.GetAsync("/api/v1/public/jobs?q=.NET&department=Engineering&location=Ahmedabad&page=1&pageSize=10");

        // Assert
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Headers.CacheControl?.Public.Should().BeTrue();
        res.Headers.CacheControl?.MaxAge.Should().Be(TimeSpan.FromSeconds(60));

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("total").GetInt32().Should().Be(1);
        doc.RootElement.GetProperty("items")[0].GetProperty("jobId").GetString().Should().Be("JOB0001");
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-API-04")]
    [Trait("Requirement", "FR-API-03")]
    public async Task Should_ReturnClosedStateAnd404ForDraft_When_GettingPublicJobDetail()
    {
        // Arrange
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-tenant-slug", "pravion");

        // Act
        var closedRes = await client.GetAsync("/api/v1/public/jobs/JOB0003");
        var draftRes = await client.GetAsync("/api/v1/public/jobs/JOB0002");

        // Assert
        closedRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using var closedDoc = JsonDocument.Parse(await closedRes.Content.ReadAsStringAsync());
        closedDoc.RootElement.GetProperty("state").GetString().Should().Be("CLOSED");

        draftRes.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var draftDoc = JsonDocument.Parse(await draftRes.Content.ReadAsStringAsync());
        draftDoc.RootElement.GetProperty("error").GetProperty("code").GetString().Should().Be("JOB_NOT_FOUND");
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-API-05")]
    [Trait("Requirement", "FR-API-04")]
    public async Task Should_AllowConfiguredOriginAndRejectDisallowedOrigin_When_CorsPreflightSent()
    {
        // Arrange
        var client = _factory.CreateClient();

        using var allowedReq = new HttpRequestMessage(HttpMethod.Options, "/api/v1/public/jobs");
        allowedReq.Headers.Add("Origin", "http://localhost:4000");
        allowedReq.Headers.Add("Access-Control-Request-Method", "GET");
        allowedReq.Headers.Add("Access-Control-Request-Headers", "x-tenant-slug");

        using var disallowedReq = new HttpRequestMessage(HttpMethod.Options, "/api/v1/public/jobs");
        disallowedReq.Headers.Add("Origin", "https://evil.example");
        disallowedReq.Headers.Add("Access-Control-Request-Method", "GET");
        disallowedReq.Headers.Add("Access-Control-Request-Headers", "x-tenant-slug");

        // Act
        var allowedRes = await client.SendAsync(allowedReq);
        var disallowedRes = await client.SendAsync(disallowedReq);

        // Assert
        allowedRes.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowOrigin).Should().BeTrue();
        allowOrigin.Should().Contain("http://localhost:4000");
        allowedRes.Headers.TryGetValues("Access-Control-Allow-Headers", out var allowHeaders).Should().BeTrue();
        string.Join(",", allowHeaders!).Should().ContainEquivalentOf("x-tenant-slug");

        disallowedRes.Headers.TryGetValues("Access-Control-Allow-Origin", out _).Should().BeFalse();
    }
}
