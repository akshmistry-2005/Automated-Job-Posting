using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.IntegrationTests.Jobs;

public sealed class JobEndpointsTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;

    public JobEndpointsTests(PlatformWebApplicationFactory factory)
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

        var pravion = new Tenant { Slug = "pravion", Name = "Pravion Technologies", IsActive = true, JobIdPadWidth = 4 };
        var acme = new Tenant { Slug = "acme", Name = "Acme Corp", IsActive = true, JobIdPadWidth = 4 };
        db.Tenants.AddRange(pravion, acme);
        await db.SaveChangesAsync();

        db.TenantSettings.AddRange(
            new TenantSetting { TenantId = pravion.Id, CompanyName = "Pravion Technologies", HrName = "Neha Kulkarni", HrEmail = "hr@pravion.example", ContactEmail = "careers@pravion.example", CareerSiteBaseUrl = "http://localhost:4000" },
            new TenantSetting { TenantId = acme.Id, CompanyName = "Acme Corp", HrName = "Alex Ray", HrEmail = "hr@acme.example", ContactEmail = "careers@acme.example", CareerSiteBaseUrl = "http://localhost:4001" }
        );

        db.Users.AddRange(
            new User { TenantId = pravion.Id, Email = "hr@pravion.example", FullName = "Neha Kulkarni", PasswordHash = hasher.HashPassword("PravionPass!123"), IsActive = true },
            new User { TenantId = acme.Id, Email = "hr@acme.example", FullName = "Alex Ray", PasswordHash = hasher.HashPassword("AcmePass!123"), IsActive = true }
        );

        await db.SaveChangesAsync();
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-JOB-02")]
    [Trait("Requirement", "FR-JOB-01")]
    public async Task Should_ProduceTwentyUniqueGapFreeIds_When_TwentyJobsCreatedInParallel()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync("hr@pravion.example", "PravionPass!123");
        var createdCodes = new ConcurrentBag<string>();

        // Act
        var tasks = Enumerable.Range(1, 20).Select(async i =>
        {
            var res = await client.PostAsJsonAsync("/api/v1/admin/jobs", new
            {
                postingDate = "2026-12-04",
                title = $"Engineer {i}",
                department = "Engineering",
                designation = "Developer",
                location = "Ahmedabad",
                yearsOfExperience = "2-4 years",
                vacancies = 1,
                skills = new[] { ".NET" },
                descriptionHtml = "<p>Build software</p>",
                platforms = new[] { "CAREER_PAGE" }
            });
            res.StatusCode.Should().Be(HttpStatusCode.Created);
            var json = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            createdCodes.Add(doc.RootElement.GetProperty("jobCode").GetString()!);
        });
        await Task.WhenAll(tasks);

        // Assert
        var expected = Enumerable.Range(1, 20).Select(n => $"JOB{n:D4}").ToList();
        createdCodes.Should().BeEquivalentTo(expected);
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-JOB-05")]
    [Trait("TestId", "TC-JOB-06")]
    [Trait("TestId", "TC-JOB-08")]
    [Trait("TestId", "TC-TEN-01")]
    [Trait("TestId", "TC-TEN-04")]
    public async Task Should_EnforceDraftConfirmCloseLifecycleAndTenantIsolation_When_ManagingJobs()
    {
        // Arrange
        var pravionClient = await CreateAuthenticatedClientAsync("hr@pravion.example", "PravionPass!123");
        var acmeClient = await CreateAuthenticatedClientAsync("hr@acme.example", "AcmePass!123");

        // Create Draft
        var createRes = await pravionClient.PostAsJsonAsync("/api/v1/admin/jobs", new
        {
            postingDate = "2026-12-04",
            title = "Senior .NET Developer",
            department = "Engineering",
            designation = "Manager",
            location = "Ahmedabad",
            yearsOfExperience = "5-8 years",
            vacancies = 2,
            skills = new[] { ".NET", "MySQL" },
            descriptionHtml = "<p>Build platform</p><script>alert(1)</script>",
            platforms = new[] { "CAREER_PAGE", "LINKEDIN" }
        });
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        using var createDoc = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync());
        var jobId = createDoc.RootElement.GetProperty("id").GetInt64();
        createDoc.RootElement.GetProperty("status").GetString().Should().Be("DRAFT");
        createDoc.RootElement.GetProperty("descriptionHtml").GetString().Should().NotContain("<script");

        // Confirm -> OPEN
        var confirmRes = await pravionClient.PostAsync($"/api/v1/admin/jobs/{jobId}/confirm", null);
        confirmRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using var confirmDoc = JsonDocument.Parse(await confirmRes.Content.ReadAsStringAsync());
        confirmDoc.RootElement.GetProperty("status").GetString().Should().Be("OPEN");

        // Tenant isolation: acme cannot list or get pravion's job
        var acmeList = await acmeClient.GetAsync("/api/v1/admin/jobs");
        acmeList.StatusCode.Should().Be(HttpStatusCode.OK);
        (await acmeList.Content.ReadAsStringAsync()).Should().NotContain("Senior .NET Developer");

        var acmeGetById = await acmeClient.GetAsync($"/api/v1/admin/jobs/{jobId}");
        acmeGetById.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Close -> CLOSED
        var closeRes = await pravionClient.PostAsync($"/api/v1/admin/jobs/{jobId}/close", null);
        closeRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using var closeDoc = JsonDocument.Parse(await closeRes.Content.ReadAsStringAsync());
        closeDoc.RootElement.GetProperty("status").GetString().Should().Be("CLOSED");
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
