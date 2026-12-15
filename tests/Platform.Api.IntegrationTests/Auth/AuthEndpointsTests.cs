using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Platform.Api.IntegrationTests.Infrastructure;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.IntegrationTests.Auth;

public sealed class AuthEndpointsTests : IClassFixture<PlatformWebApplicationFactory>, IAsyncLifetime
{
    private readonly PlatformWebApplicationFactory _factory;

    public AuthEndpointsTests(PlatformWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        _factory.Clock.UtcNow = new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc);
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
    [Trait("TestId", "TC-AUTH-01")]
    [Trait("Requirement", "FR-AUTH-01")]
    public async Task Should_Return200WithHttpOnlySameSiteLaxCookie_When_CredentialsAreValid()
    {
        // Arrange
        var client = _factory.CreateClient(new() { HandleCookies = false });

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "hr@pravion.example",
            password = "PravionPass!123"
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var setCookies = response.Headers.GetValues("Set-Cookie").ToList();
        var sessionCookie = setCookies.Should().ContainSingle(c => c.StartsWith("platform.session=", StringComparison.OrdinalIgnoreCase)).Subject;
        sessionCookie.Should().ContainEquivalentOf("httponly");
        sessionCookie.Should().ContainEquivalentOf("samesite=lax");
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-AUTH-02")]
    [Trait("Requirement", "FR-AUTH-01")]
    public async Task Should_ReturnIdentical401Message_When_PasswordWrongOrEmailUnknown()
    {
        // Arrange
        var client = _factory.CreateClient(new() { HandleCookies = false });

        // Act
        var wrongPasswordRes = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "hr@pravion.example",
            password = "WrongPassword!999"
        });
        var unknownEmailRes = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "nobody@pravion.example",
            password = "WrongPassword!999"
        });

        // Assert
        wrongPasswordRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        unknownEmailRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var body1 = await wrongPasswordRes.Content.ReadAsStringAsync();
        var body2 = await unknownEmailRes.Content.ReadAsStringAsync();
        using var doc1 = JsonDocument.Parse(body1);
        using var doc2 = JsonDocument.Parse(body2);
        doc1.RootElement.GetProperty("error").GetProperty("message").GetString()
            .Should().Be(doc2.RootElement.GetProperty("error").GetProperty("message").GetString());
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-AUTH-03")]
    [Trait("Requirement", "FR-AUTH-05")]
    public async Task Should_Return429OnSixthFailedLoginWithinFifteenMinutes_When_RetryingLogin()
    {
        // Arrange
        var client = _factory.CreateClient(new() { HandleCookies = false });

        // Act
        for (var i = 0; i < 5; i++)
        {
            var res = await client.PostAsJsonAsync("/api/v1/auth/login", new
            {
                email = "hr@pravion.example",
                password = "WrongPassword!999"
            });
            res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        var sixthRes = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "hr@pravion.example",
            password = "PravionPass!123"
        });

        // Assert
        sixthRes.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-AUTH-04")]
    [Trait("Requirement", "FR-AUTH-06")]
    public async Task Should_Return403_When_StateChangingAdminCallLacksCsrfHeader()
    {
        // Arrange
        var client = _factory.CreateClient();
        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "hr@pravion.example",
            password = "PravionPass!123"
        });
        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act
        var logoutWithoutCsrf = await client.PostAsync("/api/v1/auth/logout", null);

        // Assert
        logoutWithoutCsrf.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("TestId", "TC-AUTH-06")]
    [Trait("Requirement", "FR-AUTH-04")]
    public async Task Should_Return401_When_AdminEndpointCalledWithoutSession()
    {
        // Arrange
        var client = _factory.CreateClient(new() { HandleCookies = false });

        // Act
        var res = await client.GetAsync("/api/v1/auth/me");

        // Assert
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Level", "Integration")]
    [Trait("Requirement", "FR-AUTH-03")]
    [Trait("Requirement", "FR-AUTH-04")]
    public async Task Should_ChangePasswordAndLogout_When_CsrfHeaderProvided()
    {
        // Arrange
        var client = _factory.CreateClient();
        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "hr@pravion.example",
            password = "PravionPass!123"
        });
        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var csrfToken = ExtractCookieValue(loginRes, "platform.csrf");
        client.DefaultRequestHeaders.Add("x-csrf-token", csrfToken);

        // Act: change password
        var changeRes = await client.PostAsJsonAsync("/api/v1/auth/change-password", new
        {
            currentPassword = "PravionPass!123",
            newPassword = "NewStrongPass!456"
        });
        changeRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Act: logout
        var logoutRes = await client.PostAsync("/api/v1/auth/logout", null);
        logoutRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Assert: session ended
        var meAfterLogout = await client.GetAsync("/api/v1/auth/me");
        meAfterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Assert: new password works, old does not
        var oldPassLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "hr@pravion.example",
            password = "PravionPass!123"
        });
        oldPassLogin.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var newPassLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "hr@pravion.example",
            password = "NewStrongPass!456"
        });
        newPassLogin.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static string ExtractCookieValue(HttpResponseMessage response, string cookieName)
    {
        var header = response.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith($"{cookieName}=", StringComparison.OrdinalIgnoreCase));
        var part = header.Split(';')[0];
        return part[(cookieName.Length + 1)..];
    }
}
