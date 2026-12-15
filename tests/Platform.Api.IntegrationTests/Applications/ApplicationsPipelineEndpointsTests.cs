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
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Api.IntegrationTests.Applications;

public sealed class ApplicationsPipelineEndpointsTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;
    private long _pravionJobId;
    private long _pravionAppId;

    public ApplicationsPipelineEndpointsTests(PlatformWebApplicationFactory factory)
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
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
        var fileStore = scope.ServiceProvider.GetRequiredService<IFileStore>();

        var pravion = new Tenant { Slug = "pravion", Name = "Pravion Technologies", IsActive = true, JobIdPadWidth = 4 };
        var acme = new Tenant { Slug = "acme", Name = "Acme Corp", IsActive = true, JobIdPadWidth = 4 };
        db.Tenants.AddRange(pravion, acme);
        await db.SaveChangesAsync();

        db.TenantSettings.AddRange(
            new TenantSetting { TenantId = pravion.Id, CompanyName = "Pravion Technologies", HrName = "Neha", HrEmail = "hr@pravion.example", ContactEmail = "c@pravion.example", CareerSiteBaseUrl = "http://localhost:4000" },
            new TenantSetting { TenantId = acme.Id, CompanyName = "Acme Corp", HrName = "Alex", HrEmail = "hr@acme.example", ContactEmail = "c@acme.example", CareerSiteBaseUrl = "http://localhost:4001" }
        );

        db.Users.AddRange(
            new User { TenantId = pravion.Id, Email = "hr@pravion.example", FullName = "Neha", PasswordHash = hasher.HashPassword("PravionPass!123"), IsActive = true },
            new User { TenantId = acme.Id, Email = "hr@acme.example", FullName = "Alex", PasswordHash = hasher.HashPassword("AcmePass!123"), IsActive = true }
        );

        var job = new Job
        {
            TenantId = pravion.Id, JobCode = "JOB0001", Title = "Senior .NET Developer",
            Designation = "Manager", Department = "Engineering", Location = "Ahmedabad",
            YearsExperienceText = "5-8 years", Vacancies = 2, PostingDate = new DateOnly(2026, 12, 4),
            SkillsJson = "[\".NET\"]", DescriptionHtml = "<p>Build</p>", DescriptionText = "Build",
            PlatformsJson = "[\"CAREER_PAGE\",\"LINKEDIN\"]", Status = JobStatus.OPEN, UpdatedAt = DateTime.UtcNow
        };
        db.Jobs.Add(job);
        await db.SaveChangesAsync();
        _pravionJobId = job.Id;

        await using var rStream = new MemoryStream("%PDF-1.7\nresume"u8.ToArray());
        await using var cStream = new MemoryStream("%PDF-1.7\ncover"u8.ToArray());
        var storedR = await fileStore.SaveAsync(pravion.Id, FilePurpose.RESUME, rStream);
        var storedC = await fileStore.SaveAsync(pravion.Id, FilePurpose.COVER_LETTER, cStream);

        var rFile = new FileRecord { TenantId = pravion.Id, Purpose = FilePurpose.RESUME, StorageKey = storedR.StorageKey, OriginalName = "resume.pdf", MimeType = "application/pdf", SizeBytes = storedR.SizeBytes, Sha256 = storedR.Sha256, CreatedAt = DateTime.UtcNow };
        var cFile = new FileRecord { TenantId = pravion.Id, Purpose = FilePurpose.COVER_LETTER, StorageKey = storedC.StorageKey, OriginalName = "cover.pdf", MimeType = "application/pdf", SizeBytes = storedC.SizeBytes, Sha256 = storedC.Sha256, CreatedAt = DateTime.UtcNow };
        db.Files.AddRange(rFile, cFile);
        await db.SaveChangesAsync();

        var app = new DomainApplication
        {
            TenantId = pravion.Id,
            JobId = job.Id,
            ApplicationCode = "APP-2026-0001",
            FullName = "Riya Patel",
            Email = "riya@example.com",
            EmailNormalized = "riya@example.com",
            TotalExperienceYears = 4,
            SkillsText = ".NET, MySQL",
            ResumeFileId = rFile.Id,
            CoverLetterFileId = cFile.Id,
            ConsentAcceptedAt = DateTime.UtcNow,
            Status = ApplicationStatus.Applied,
            SourceLabel = "LinkedIn",
            UtmSource = "linkedin",
            CreatedAt = DateTime.UtcNow
        };
        db.Applications.Add(app);
        await db.SaveChangesAsync();
        _pravionAppId = app.Id;
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-APP-01")]
    [Trait("TestId", "TC-APP-03")]
    [Trait("TestId", "TC-APP-06")]
    [Trait("TestId", "TC-APP-09")]
    [Trait("TestId", "TC-TEN-04")]
    public async Task Should_EnforcePipelineCountsFileAuthTenantIsolationAndHardDelete_When_ManagingApplications()
    {
        // Unauthenticated resume request -> 401 (TC-APP-06)
        var anonClient = _factory.CreateClient();
        var anonResume = await anonClient.GetAsync($"/api/v1/admin/applications/{_pravionAppId}/resume");
        anonResume.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Tenant acme requests pravion application or resume -> 404 (TC-APP-06, TC-TEN-04)
        var acmeClient = await CreateAuthenticatedClientAsync("hr@acme.example", "AcmePass!123");
        (await acmeClient.GetAsync($"/api/v1/admin/applications/{_pravionAppId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await acmeClient.GetAsync($"/api/v1/admin/applications/{_pravionAppId}/resume")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Pravion HR checks posted-jobs counts, downloads resume, shortlists, checks shortlisted table, then deletes
        var pravionClient = await CreateAuthenticatedClientAsync("hr@pravion.example", "PravionPass!123");

        var resumeRes = await pravionClient.GetAsync($"/api/v1/admin/applications/{_pravionAppId}/resume");
        resumeRes.StatusCode.Should().Be(HttpStatusCode.OK);
        resumeRes.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");

        var shortlistRes = await pravionClient.PostAsync($"/api/v1/admin/applications/{_pravionAppId}/shortlist", null);
        shortlistRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var cardsRes = await pravionClient.GetAsync("/api/v1/admin/posted-jobs");
        using var cardsDoc = JsonDocument.Parse(await cardsRes.Content.ReadAsStringAsync());
        cardsDoc.RootElement[0].GetProperty("totalApplications").GetInt32().Should().Be(1);
        cardsDoc.RootElement[0].GetProperty("shortlistedCount").GetInt32().Should().Be(1);

        var shortlistedRes = await pravionClient.GetAsync($"/api/v1/admin/jobs/{_pravionJobId}/shortlisted");
        (await shortlistedRes.Content.ReadAsStringAsync()).Should().Contain("Riya Patel");

        // Delete applicant (TC-APP-09)
        var deleteRes = await pravionClient.DeleteAsync($"/api/v1/admin/applications/{_pravionAppId}");
        deleteRes.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await pravionClient.GetAsync($"/api/v1/admin/applications/{_pravionAppId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
    {
        var client = _factory.CreateClient();
        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var header = loginRes.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith("platform.csrf=", StringComparison.OrdinalIgnoreCase));
        var csrf = header.Split(';')[0]["platform.csrf=".Length..];
        client.DefaultRequestHeaders.Add("x-csrf-token", csrf);
        return client;
    }
}
