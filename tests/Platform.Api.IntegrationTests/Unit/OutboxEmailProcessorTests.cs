using FluentAssertions;
using Platform.Infrastructure.Email;
using Platform.Infrastructure.Security;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class OutboxEmailProcessorTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-06")]
    [Trait("Requirement", "FR-OUT-02")]
    public void Should_ComputeExponentialBackoffDelay_When_RetriesIncrement()
    {
        var now = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);

        OutboxEmailProcessor.ComputeNextAttemptAt(now, 1).Should().Be(now.AddSeconds(10));
        OutboxEmailProcessor.ComputeNextAttemptAt(now, 2).Should().Be(now.AddSeconds(20));
        OutboxEmailProcessor.ComputeNextAttemptAt(now, 3).Should().Be(now.AddSeconds(40));
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-09")]
    [Trait("Requirement", "NFR-SEC-02")]
    public void Should_RejectInvalidKeysAndTamperedCiphertext_When_UsingAesGcm()
    {
        var actBadKey = () => new AesGcmEncryptionService("not-base64-key!");
        actBadKey.Should().Throw<InvalidOperationException>();

        var validKey = Convert.ToBase64String(new byte[32]);
        var svc = new AesGcmEncryptionService(validKey);
        var cipher = svc.Encrypt("secret-123");
        var tampered = cipher[..^2] + (cipher[^2] == 'A' ? "BB" : "AA");

        var actTamper = () => svc.Decrypt(tampered);
        actTamper.Should().Throw<Exception>();
    }
}
