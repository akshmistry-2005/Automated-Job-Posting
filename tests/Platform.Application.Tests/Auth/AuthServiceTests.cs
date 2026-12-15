using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Common.Models;
using Platform.Application.Features.Auth;
using Platform.Domain.Entities;
using Platform.Domain.Exceptions;

namespace Platform.Application.Tests.Auth;

public sealed class AuthServiceTests
{
    private readonly IAuthRepository _authRepo = Substitute.For<IAuthRepository>();
    private readonly IPasswordHashService _hasher = Substitute.For<IPasswordHashService>();
    private readonly ILoginThrottleService _throttle = Substitute.For<ILoginThrottleService>();
    private readonly ITenantContext _tenantContext = Substitute.For<ITenantContext>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    private AuthService CreateSut() => new(_authRepo, _hasher, _throttle, _tenantContext, _audit, _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-AUTH-01")]
    public async Task Should_ReturnUserAndResetThrottle_When_LoginCredentialsValid()
    {
        // Arrange
        var now = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);
        _clock.UtcNow.Returns(now);
        var tenant = new Tenant { Id = 1, Slug = "pravion", Name = "Pravion Technologies", IsActive = true };
        var user = new User { Id = 10, TenantId = 1, Email = "hr@pravion.example", FullName = "Neha Kulkarni", PasswordHash = "HASH", IsActive = true };
        _authRepo.FindByEmailAsync("hr@pravion.example", Arg.Any<CancellationToken>())
            .Returns(new UserWithTenant(user, tenant, "Pravion Technologies"));
        _hasher.VerifyPassword("HASH", "ValidPass!1").Returns(true);

        var sut = CreateSut();

        // Act
        var result = await sut.LoginAsync(new LoginRequest("  HR@Pravion.Example ", "ValidPass!1"), "127.0.0.1");

        // Assert
        result.UserId.Should().Be(10);
        result.TenantId.Should().Be(1);
        result.TenantSlug.Should().Be("pravion");
        _throttle.Received(1).Reset("127.0.0.1", "hr@pravion.example");
        await _authRepo.Received(1).UpdateLastLoginAsync(10, now, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-AUTH-05")]
    public async Task Should_Throw429DomainException_When_LoginIsThrottled()
    {
        // Arrange
        _throttle.IsBlocked("127.0.0.1", "hr@pravion.example").Returns(true);
        var sut = CreateSut();

        // Act
        var act = () => sut.LoginAsync(new LoginRequest("hr@pravion.example", "AnyPass!1"), "127.0.0.1");

        // Assert
        var ex = await act.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(429);
        ex.Which.Code.Should().Be("RATE_LIMITED");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-AUTH-01")]
    public async Task Should_ThrowIdentical401Message_When_UserNotFoundOrPasswordWrong()
    {
        // Arrange
        var tenant = new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", IsActive = true };
        var user = new User { Id = 10, TenantId = 1, Email = "hr@pravion.example", PasswordHash = "HASH", IsActive = true };
        _authRepo.FindByEmailAsync("hr@pravion.example", Arg.Any<CancellationToken>())
            .Returns(new UserWithTenant(user, tenant, "Pravion"));
        _authRepo.FindByEmailAsync("unknown@pravion.example", Arg.Any<CancellationToken>())
            .Returns((UserWithTenant?)null);
        _hasher.VerifyPassword("HASH", Arg.Any<string>()).Returns(false);

        var sut = CreateSut();

        // Act
        var exWrongPass = await Assert.ThrowsAsync<DomainException>(() =>
            sut.LoginAsync(new LoginRequest("hr@pravion.example", "bad"), "127.0.0.1"));
        var exUnknownEmail = await Assert.ThrowsAsync<DomainException>(() =>
            sut.LoginAsync(new LoginRequest("unknown@pravion.example", "bad"), "127.0.0.1"));

        // Assert
        exWrongPass.HttpStatus.Should().Be(401);
        exUnknownEmail.HttpStatus.Should().Be(401);
        exWrongPass.Message.Should().Be(exUnknownEmail.Message);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-AUTH-03")]
    public async Task Should_Throw400DomainException_When_ChangePasswordCurrentPasswordWrong()
    {
        // Arrange
        var tenant = new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", IsActive = true };
        var user = new User { Id = 10, TenantId = 1, Email = "hr@pravion.example", PasswordHash = "HASH", IsActive = true };
        _authRepo.FindByIdAsync(10, Arg.Any<CancellationToken>())
            .Returns(new UserWithTenant(user, tenant, "Pravion"));
        _hasher.VerifyPassword("HASH", "WrongCurrent").Returns(false);

        var sut = CreateSut();

        // Act
        var act = () => sut.ChangePasswordAsync(10, new ChangePasswordRequest("WrongCurrent", "NewStrongPass!1"), "127.0.0.1");

        // Assert
        var ex = await act.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(400);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-AUTH-03")]
    public async Task Should_UpdatePasswordHashAndLogAudit_When_CurrentPasswordMatches()
    {
        // Arrange
        var tenant = new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", IsActive = true };
        var user = new User { Id = 10, TenantId = 1, Email = "hr@pravion.example", PasswordHash = "OLD", IsActive = true };
        _authRepo.FindByIdAsync(10, Arg.Any<CancellationToken>())
            .Returns(new UserWithTenant(user, tenant, "Pravion"));
        _hasher.VerifyPassword("OLD", "OldPass!123").Returns(true);
        _hasher.HashPassword("NewStrongPass!1").Returns("NEW_HASH");

        var sut = CreateSut();

        // Act
        await sut.ChangePasswordAsync(10, new ChangePasswordRequest("OldPass!123", "NewStrongPass!1"), "127.0.0.1");

        // Assert
        await _authRepo.Received(1).UpdatePasswordHashAsync(10, "NEW_HASH", Arg.Any<CancellationToken>());
        await _audit.Received(1).LogAsync("10", "AUTH_CHANGE_PASSWORD", "User", "10", null, "127.0.0.1", Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-AUTH-04")]
    public async Task Should_ReturnCurrentUserOrThrow401_When_ResolvingById()
    {
        // Arrange
        var tenant = new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", IsActive = true };
        var user = new User { Id = 10, TenantId = 1, Email = "hr@pravion.example", FullName = "Neha", IsActive = true };
        _authRepo.FindByIdAsync(10, Arg.Any<CancellationToken>())
            .Returns(new UserWithTenant(user, tenant, "Pravion Technologies"));
        _authRepo.FindByIdAsync(99, Arg.Any<CancellationToken>())
            .Returns((UserWithTenant?)null);

        var sut = CreateSut();

        // Act
        var dto = await sut.GetCurrentUserAsync(10);
        var actMissing = () => sut.GetCurrentUserAsync(99);

        // Assert
        dto.CompanyName.Should().Be("Pravion Technologies");
        var ex = await actMissing.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(401);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-API-09")]
    public void Should_RegisterApplicationServicesAndCreateErrorModel_When_Configured()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton(_authRepo);
        services.AddSingleton(_hasher);
        services.AddSingleton(_throttle);
        services.AddSingleton(_tenantContext);
        services.AddSingleton(_audit);
        services.AddSingleton(_clock);

        // Act
        services.AddApplication();
        var error = new ApiErrorResponse(new ApiErrorDetail("ERR", "msg"));

        // Assert
        services.Should().Contain(sd => sd.ServiceType == typeof(IAuthService));
        services.Should().Contain(sd => sd.ServiceType == typeof(IValidator<LoginRequest>));
        services.Should().Contain(sd => sd.ServiceType == typeof(IValidator<ChangePasswordRequest>));
        error.Error.Code.Should().Be("ERR");
        error.Error.Message.Should().Be("msg");
        error.Error.Fields.Should().BeNull();
    }
}
