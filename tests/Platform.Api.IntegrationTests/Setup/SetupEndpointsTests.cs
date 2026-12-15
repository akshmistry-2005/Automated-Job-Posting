using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.IntegrationTests.Setup;

public sealed class SetupEndpointsTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;

    public SetupEndpointsTests(PlatformWebApplicationFactory factory)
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
        db.Tenants.Add(pravion);
        await db.SaveChangesAsync();

        db.TenantSettings.Add(new TenantSetting
        {
            TenantId = pravion.Id,
            CompanyName = "Pravion Technologies",
            Address = "Ahmedabad",
            ContactEmail = "careers@pravion.example",
            HrName = "Neha Kulkarni",
            HrEmail = "hr@pravion.example",
            CareerSiteBaseUrl = "http://localhost:4000"
        });

        db.TenantOrigins.Add(new TenantOrigin { TenantId = pravion.Id, Origin = "http://localhost:4000" });

        db.Users.Add(new User
        {
            TenantId = pravion.Id,
            Email = "hr@pravion.example",
            FullName = "Neha Kulkarni",
            PasswordHash = hasher.HashPassword("PravionPass!123"),
            IsActive = true
        });

        await db.SaveChangesAsync();
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("Requirement", "FR-SET-01")]
    [Trait("Requirement", "FR-SET-05")]
    [Trait("Requirement", "FR-SET-07")]
    public async Task Should_UpdateCompanyProfileOriginsAndLogo_When_AuthenticatedWithCsrf()
    {
        // Arrange
        var client = _factory.CreateClient();
        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "hr@pravion.example",
            password = "PravionPass!123"
        });
        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var csrf = ExtractCookieValue(loginRes, "platform.csrf");
        client.DefaultRequestHeaders.Add("x-csrf-token", csrf);

        // Act: update company profile & job id pad width
        var updateRes = await client.PutAsJsonAsync("/api/v1/admin/settings/company", new
        {
            companyName = "Pravion Technologies Pvt Ltd",
            address = "Level 6, Orion Towers",
            contactEmail = "jobs@pravion.example",
            hrName = "Neha Kulkarni",
            hrEmail = "hr@pravion.example",
            careerSiteBaseUrl = "http://localhost:4000",
            jobIdPadWidth = 5
        });

        updateRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act: upload valid PNG logo
        byte[] validPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(validPng);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        form.Add(fileContent, "file", "logo.png");

        var logoUploadRes = await client.PostAsync("/api/v1/admin/settings/logo", form);
        logoUploadRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act: download logo
        var logoGetRes = await client.GetAsync("/api/v1/admin/settings/logo");
        logoGetRes.StatusCode.Should().Be(HttpStatusCode.OK);
        logoGetRes.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");

        // Act: update origins
        var originsRes = await client.PutAsJsonAsync("/api/v1/admin/settings/origins", new
        {
            origins = new[] { "http://localhost:4000", "https://pravion.pages.dev" }
        });
        originsRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var originsJson = await originsRes.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(originsJson);
        doc.RootElement.GetProperty("origins").GetArrayLength().Should().Be(2);
    }

    private static string ExtractCookieValue(HttpResponseMessage response, string cookieName)
    {
        var header = response.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith($"{cookieName}=", StringComparison.OrdinalIgnoreCase));
        var part = header.Split(';')[0];
        return part[(cookieName.Length + 1)..];
    }
}
