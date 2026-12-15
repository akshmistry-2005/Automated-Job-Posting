using System.Security.Cryptography;
using FluentAssertions;
using Platform.Infrastructure.Security;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class AesGcmEncryptionTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EML-09")]
    [Trait("Requirement", "NFR-SEC-02")]
    public void Should_EncryptAndDecryptRoundTripWithUniqueNonces_When_UsingAesGcm()
    {
        // Arrange
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var service = new AesGcmEncryptionService(key);
        const string secret = "smtp-app-password-secret";

        // Act
        var c1 = service.Encrypt(secret);
        var c2 = service.Encrypt(secret);

        // Assert
        c1.Should().NotBe(secret);
        c1.Should().NotBe(c2);
        service.Decrypt(c1).Should().Be(secret);
        service.Decrypt(c2).Should().Be(secret);
    }
}
