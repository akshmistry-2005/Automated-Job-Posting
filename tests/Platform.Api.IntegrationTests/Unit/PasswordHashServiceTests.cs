using FluentAssertions;
using Platform.Application.Common.Interfaces;
using Platform.Infrastructure.Security;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class PasswordHashServiceTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-AUTH-05")]
    [Trait("Requirement", "NFR-SEC-01")]
    public void Should_AcceptRightPasswordAndRejectWrongOneWithUniqueSaltedHashes_When_HashingPasswords()
    {
        // Arrange
        IPasswordHashService hasher = new PasswordHashService();
        const string password = "StrongPassword!123";

        // Act
        var hash1 = hasher.HashPassword(password);
        var hash2 = hasher.HashPassword(password);

        // Assert
        hash1.Should().NotBeNullOrWhiteSpace();
        hash1.Should().NotBe(password);
        hash1.Should().NotBe(hash2);
        hasher.VerifyPassword(hash1, password).Should().BeTrue();
        hasher.VerifyPassword(hash1, "WrongPassword!123").Should().BeFalse();
    }
}
