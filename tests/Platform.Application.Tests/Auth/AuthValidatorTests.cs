using FluentAssertions;
using Platform.Application.Features.Auth;

namespace Platform.Application.Tests.Auth;

public sealed class AuthValidatorTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-AUTH-01")]
    public void Should_FailValidation_When_LoginEmailOrPasswordEmpty()
    {
        // Arrange
        var validator = new LoginRequestValidator();
        var request = new LoginRequest("", "");

        // Act
        var result = validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(LoginRequest.Email));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(LoginRequest.Password));
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-AUTH-03")]
    public void Should_FailValidation_When_NewPasswordTooShort()
    {
        // Arrange
        var validator = new ChangePasswordRequestValidator();
        var request = new ChangePasswordRequest("OldPass!123", "short");

        // Act
        var result = validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(ChangePasswordRequest.NewPassword));
    }
}
