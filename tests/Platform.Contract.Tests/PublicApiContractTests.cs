using System.Text.Json;
using FluentAssertions;
using NJsonSchema;
using NSubstitute;
using Platform.Application.Common.Models;
using Platform.Application.Features.Public;
using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Contract.Tests;

public sealed class PublicApiContractTests
{
    private static readonly JsonSerializerOptions WebJsonOptions = new(JsonSerializerDefaults.Web);

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "JobPlatform.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate repository root.");
    }

    private static async Task<JsonSchema> LoadSchemaAsync(string fileName)
    {
        var path = Path.Combine(FindRepoRoot(), "docs", "contracts", fileName);
        return await JsonSchema.FromFileAsync(path);
    }

    [Fact]
    [Trait("Level", "Contract")]
    [Trait("TestId", "TC-API-01")]
    [Trait("Requirement", "FR-API-01")]
    [Trait("Requirement", "FR-API-02")]
    public async Task Should_MatchListDetailAndSitemapSchemas_When_SerializingPublicJobsResponses()
    {
        // Arrange
        var repo = Substitute.For<IPublicJobsRepository>();
        repo.ListNonDraftJobsAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new Job
            {
                Id = 1,
                TenantId = 1,
                JobCode = "JOB0007",
                Title = "Senior .NET Developer",
                Designation = "Manager",
                Department = "Engineering",
                Location = "Ahmedabad",
                YearsExperienceText = "5-8 years",
                Vacancies = 2,
                PostingDate = new DateOnly(2026, 12, 4),
                SkillsJson = "[\".NET\",\"MySQL\",\"Angular\"]",
                DescriptionHtml = "<p>Build and own services</p>",
                DescriptionText = "Build and own services for our hiring platform.",
                PlatformsJson = "[\"CAREER_PAGE\"]",
                Status = JobStatus.OPEN,
                UpdatedAt = new DateTime(2026, 12, 4, 9, 30, 0, DateTimeKind.Utc)
            }
        ]);
        repo.FindNonDraftByCodeAsync("JOB0007", Arg.Any<CancellationToken>())
            .Returns(call => repo.ListNonDraftJobsAsync().Result[0]);

        var service = new PublicJobsService(repo);

        // Act
        var listJson = JsonSerializer.Serialize(await service.ListJobsAsync(new PublicJobsQuery(null, null, null)), WebJsonOptions);
        var detailJson = JsonSerializer.Serialize(await service.GetJobDetailAsync("JOB0007"), WebJsonOptions);
        var sitemapJson = JsonSerializer.Serialize(await service.GetSitemapDataAsync(), WebJsonOptions);

        // Assert
        var listSchema = await LoadSchemaAsync("job-list-response.schema.json");
        var detailSchema = await LoadSchemaAsync("job-detail.schema.json");
        var sitemapSchema = await LoadSchemaAsync("sitemap-data.schema.json");

        listSchema.Validate(listJson).Should().BeEmpty();
        detailSchema.Validate(detailJson).Should().BeEmpty();
        sitemapSchema.Validate(sitemapJson).Should().BeEmpty();
    }

    [Fact]
    [Trait("Level", "Contract")]
    [Trait("TestId", "TC-API-14")]
    [Trait("Requirement", "FR-API-09")]
    public async Task Should_MatchErrorSchema_When_SerializingApiErrorResponse()
    {
        // Arrange
        var schema = await LoadSchemaAsync("error-response.schema.json");
        var errWithFields = new ApiErrorResponse(new ApiErrorDetail(
            "VALIDATION_ERROR",
            "Validation failed.",
            new Dictionary<string, string[]> { ["totalExperienceYears"] = ["Required."] }));
        var errSimple = new ApiErrorResponse(new ApiErrorDetail("TENANT_NOT_FOUND", "Tenant was not found."));

        // Act
        var json1 = JsonSerializer.Serialize(errWithFields, WebJsonOptions);
        var json2 = JsonSerializer.Serialize(errSimple, WebJsonOptions);

        // Assert
        schema.Validate(json1).Should().BeEmpty();
        schema.Validate(json2).Should().BeEmpty();
    }

    [Fact]
    [Trait("Level", "Contract")]
    [Trait("TestId", "TC-API-06")]
    [Trait("Requirement", "FR-API-06")]
    public async Task Should_MatchApplicationResultSchema_When_SerializingApplyResponse()
    {
        var schema = await LoadSchemaAsync("application-result.schema.json");
        var result = new PublicApplyResultDto("APP-2026-0001", "Application submitted successfully.");
        var json = JsonSerializer.Serialize(result, WebJsonOptions);

        schema.Validate(json).Should().BeEmpty();
    }

    [Fact]
    [Trait("Level", "Contract")]
    [Trait("TestId", "TC-API-16")]
    [Trait("Requirement", "FR-API-01")]
    public async Task Should_MatchPublicSchemas_When_ValidatingWebsiteMockFixtures()
    {
        // Arrange: mirrors the website MOCK_JOBS fixture shape from Pravion website
        var detailSchema = await LoadSchemaAsync("job-detail.schema.json");
        var listSchema = await LoadSchemaAsync("job-list-response.schema.json");

        var mockDetailJson = """
        {
          "jobId": "JOB0001",
          "title": "Senior Angular & SSR Engineer",
          "designation": "Senior Frontend Engineer",
          "department": "Engineering",
          "location": "Vadodara, Gujarat (Hybrid)",
          "yearsOfExperience": "4-8 years",
          "vacancies": 2,
          "postedDate": "2026-11-26",
          "skills": ["Angular", "TypeScript", "Angular SSR"],
          "summary": "Architect high-performance, accessible web applications using Angular Signals.",
          "descriptionHtml": "<p>Pravion Technologies is looking for a Senior Angular &amp; SSR Engineer.</p>",
          "state": "OPEN",
          "updatedAt": "2026-11-28T09:00:00.000Z"
        }
        """;

        var mockListJson = """
        {
          "items": [
            {
              "jobId": "JOB0001",
              "title": "Senior Angular & SSR Engineer",
              "designation": "Senior Frontend Engineer",
              "department": "Engineering",
              "location": "Vadodara, Gujarat (Hybrid)",
              "yearsOfExperience": "4-8 years",
              "vacancies": 2,
              "postedDate": "2026-11-26",
              "skills": ["Angular", "TypeScript", "Angular SSR"],
              "summary": "Architect high-performance, accessible web applications using Angular Signals."
            }
          ],
          "page": 1,
          "pageSize": 10,
          "total": 1,
          "totalPages": 1,
          "filters": {
            "departments": ["Engineering"],
            "locations": ["Vadodara, Gujarat (Hybrid)"]
          }
        }
        """;

        // Act & Assert
        detailSchema.Validate(mockDetailJson).Should().BeEmpty();
        listSchema.Validate(mockListJson).Should().BeEmpty();
    }
}
