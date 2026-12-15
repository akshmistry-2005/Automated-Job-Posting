using System.Text;
using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Interviews;
using Platform.Domain.Entities;
using Platform.Domain.Exceptions;

namespace Platform.Application.Tests.Interviews;

public sealed class GoogleConnectionServiceTests
{
    private readonly IGoogleAndInterviewRepository _repo = Substitute.For<IGoogleAndInterviewRepository>();
    private readonly IGoogleOAuthClient _oauth = Substitute.For<IGoogleOAuthClient>();
    private readonly ISecretEncryptionService _encryption = Substitute.For<ISecretEncryptionService>();
    private readonly ITenantContext _tenant = Substitute.For<ITenantContext>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    public GoogleConnectionServiceTests()
    {
        _tenant.TenantId.Returns(1L);
        _clock.UtcNow.Returns(new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc));
        _oauth.IsConfigured.Returns(true);
    }

    private GoogleConnectionService CreateSut() =>
        new(_repo, _oauth, _encryption, _tenant, _audit, _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-SET-04")]
    [Trait("Requirement", "FR-SET-04")]
    [Trait("Requirement", "NFR-SEC-02")]
    public async Task Should_BuildConnectUrlStoreEncryptedRefreshTokenAndDisconnect_When_ManagingGoogleConnection()
    {
        // Arrange
        var rawStatePayload = "1|hr@pravion.example|" + _clock.UtcNow.Ticks;
        var encryptedState = Convert.ToBase64String(Encoding.UTF8.GetBytes("enc-state"));
        _encryption.Encrypt(rawStatePayload).Returns(encryptedState);
        _encryption.Decrypt(encryptedState).Returns(rawStatePayload);
        _encryption.Encrypt("refresh-xyz").Returns("v1:enc-refresh");
        _oauth.BuildAuthorizationUrl(Arg.Any<string>(), true)
            .Returns(call => $"https://accounts.google.com/o/oauth2/v2/auth?state={Uri.EscapeDataString(call.ArgAt<string>(0))}");
        _oauth.ExchangeCodeAsync("auth-code", Arg.Any<CancellationToken>())
            .Returns(new GoogleOAuthTokenResult("hr@pravion.example", "access-1", "refresh-xyz"));

        GoogleConnection? stored = null;
        _repo.GetGoogleConnectionForTenantAsync(1L, Arg.Any<CancellationToken>()).Returns(_ => stored);
        _repo.GetGoogleConnectionAsync(Arg.Any<CancellationToken>()).Returns(_ => stored);
        _repo.When(r => r.UpsertGoogleConnectionAsync(Arg.Any<GoogleConnection>(), Arg.Any<CancellationToken>()))
            .Do(c => stored = c.Arg<GoogleConnection>());
        _repo.When(r => r.DeleteGoogleConnectionAsync(Arg.Any<GoogleConnection>(), Arg.Any<CancellationToken>()))
            .Do(_ => stored = null);

        var sut = CreateSut();

        // Act
        var urlDto = await sut.CreateConnectUrlAsync("hr@pravion.example", "127.0.0.1");
        var stateQuery = Uri.UnescapeDataString(urlDto.AuthorizationUrl.Split("state=")[1]);
        var connected = await sut.HandleCallbackAsync("auth-code", stateQuery);
        var status = await sut.GetStatusAsync();
        await sut.DisconnectAsync("hr@pravion.example", "127.0.0.1");
        var disconnected = await sut.GetStatusAsync();

        // Assert
        connected.Connected.Should().BeTrue();
        connected.AccountEmail.Should().Be("hr@pravion.example");
        stored.Should().BeNull();
        status.Connected.Should().BeTrue();
        disconnected.Connected.Should().BeFalse();
        disconnected.AccountEmail.Should().BeNull();
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-04")]
    public async Task Should_Throw409_When_GoogleClientIdNotConfigured()
    {
        _oauth.IsConfigured.Returns(false);
        var sut = CreateSut();

        var act = () => sut.CreateConnectUrlAsync("1", "127.0.0.1");
        var ex = await act.Should().ThrowAsync<DomainException>();
        ex.Which.HttpStatus.Should().Be(409);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-04")]
    public async Task Should_RejectExpiredOrTamperedStateAndMissingRefreshToken_When_HandlingCallback()
    {
        var sut = CreateSut();

        var actEmpty = () => sut.HandleCallbackAsync("", "");
        (await actEmpty.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(400);

        _encryption.Decrypt("bad").Returns(_ => throw new InvalidOperationException("bad ciphertext"));
        var invalidState = Convert.ToBase64String(Encoding.UTF8.GetBytes("bad"));
        var actTampered = () => sut.HandleCallbackAsync("code", invalidState);
        (await actTampered.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("INVALID_OAUTH_STATE");

        var oldTicks = _clock.UtcNow.AddMinutes(-30).Ticks;
        var expiredPlain = $"1|hr@pravion.example|{oldTicks}";
        _encryption.Decrypt("enc-exp").Returns(expiredPlain);
        var expState = Convert.ToBase64String(Encoding.UTF8.GetBytes("enc-exp"));
        var actExpired = () => sut.HandleCallbackAsync("code", expState);
        (await actExpired.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("OAUTH_STATE_EXPIRED");

        var validPlain = $"1|hr@pravion.example|{_clock.UtcNow.Ticks}";
        _encryption.Decrypt("enc-ok").Returns(validPlain);
        var okState = Convert.ToBase64String(Encoding.UTF8.GetBytes("enc-ok"));
        _oauth.ExchangeCodeAsync("code-no-ref", Arg.Any<CancellationToken>())
            .Returns(new GoogleOAuthTokenResult("hr@pravion.example", "acc", null));
        _repo.GetGoogleConnectionForTenantAsync(1L, Arg.Any<CancellationToken>()).Returns((GoogleConnection?)null);

        var actNoRefresh = () => sut.HandleCallbackAsync("code-no-ref", okState);
        (await actNoRefresh.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("MISSING_REFRESH_TOKEN");
    }
}
