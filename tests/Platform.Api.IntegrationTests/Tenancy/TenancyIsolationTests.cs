using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.IntegrationTests.Tenancy;

public sealed class TenancyIsolationTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;
    private long _pravionId;
    private long _acmeId;

    public TenancyIsolationTests(PlatformWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        await SeedTenantsAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task SeedTenantsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();

        var pravion = new Tenant { Slug = "pravion", Name = "Pravion Technologies", IsActive = true, JobIdPadWidth = 4 };
        var acme = new Tenant { Slug = "acme", Name = "Acme Corp", IsActive = true, JobIdPadWidth = 4 };
        db.Tenants.AddRange(pravion, acme);
        await db.SaveChangesAsync();

        _pravionId = pravion.Id;
        _acmeId = acme.Id;

        db.TenantSettings.AddRange(
            new TenantSetting { TenantId = pravion.Id, CompanyName = "Pravion Technologies", HrName = "Neha Kulkarni", HrEmail = "hr@pravion.example", ContactEmail = "careers@pravion.example", CareerSiteBaseUrl = "http://localhost:4000" },
            new TenantSetting { TenantId = acme.Id, CompanyName = "Acme Corp", HrName = "Alex Ray", HrEmail = "hr@acme.example", ContactEmail = "careers@acme.example", CareerSiteBaseUrl = "http://localhost:4001" }
        );

        db.TenantOrigins.AddRange(
            new TenantOrigin { TenantId = pravion.Id, Origin = "http://localhost:4000" },
            new TenantOrigin { TenantId = acme.Id, Origin = "http://localhost:4001" }
        );

        db.Users.AddRange(
            new User { TenantId = pravion.Id, Email = "hr@pravion.example", FullName = "Neha Kulkarni", PasswordHash = hasher.HashPassword("PravionPass!123"), IsActive = true },
            new User { TenantId = acme.Id, Email = "hr@acme.example", FullName = "Alex Ray", PasswordHash = hasher.HashPassword("AcmePass!123"), IsActive = true }
        );

        await db.SaveChangesAsync();
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-TEN-01")]
    [Trait("Requirement", "FR-AUTH-02")]
    public async Task Should_IsolateTenantOwnedQueriesToCurrentTenant_When_QueryingDbContext()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();

        tenantContext.SetTenant(_pravionId, "pravion");

        // Act
        var origins = await db.TenantOrigins.Select(o => o.Origin).ToListAsync();

        // Assert
        origins.Should().ContainSingle().Which.Should().Be("http://localhost:4000");
        origins.Should().NotContain("http://localhost:4001");
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-TEN-02")]
    [Trait("Requirement", "FR-API-04")]
    public async Task Should_Return404TenantNotFound_When_PublicApiCalledWithUnknownSlug()
    {
        // Arrange
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-tenant-slug", "unknown-company");

        // Act
        var res = await client.GetAsync("/api/v1/public/jobs");

        // Assert
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var json = await res.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("error").GetProperty("code").GetString().Should().Be("TENANT_NOT_FOUND");
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-TEN-04")]
    [Trait("Requirement", "FR-AUTH-02")]
    public async Task Should_ReturnNullOr404_When_TenantRequestsAnotherTenantsRecordById()
    {
        // Arrange
        long pravionOriginId;
        using (var pravionScope = _factory.Services.CreateScope())
        {
            var tc = pravionScope.ServiceProvider.GetRequiredService<ITenantContext>();
            tc.SetTenant(_pravionId, "pravion");
            var db = pravionScope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            pravionOriginId = await db.TenantOrigins.Select(o => o.Id).FirstAsync();
        }

        // Act: switch context to acme and query pravion's id
        using var acmeScope = _factory.Services.CreateScope();
        var acmeTc = acmeScope.ServiceProvider.GetRequiredService<ITenantContext>();
        acmeTc.SetTenant(_acmeId, "acme");
        var acmeDb = acmeScope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var crossTenantRecord = await acmeDb.TenantOrigins.FirstOrDefaultAsync(o => o.Id == pravionOriginId);

        // Assert
        crossTenantRecord.Should().BeNull();
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("Requirement", "NFR-OBS-01")]
    public async Task Should_ReturnHealthyDatabaseStatusAndCorrelationId_When_HealthEndpointCalled()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var res = await client.GetAsync("/health");

        // Assert
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        var json = await res.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("database").GetString().Should().Be("Healthy");
    }
}
