using FluentAssertions;
using Platform.Api.IntegrationTests.TestDoubles;
using Platform.Infrastructure.Security;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class LoginThrottleServiceTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-AUTH-03")]
    [Trait("Requirement", "FR-AUTH-05")]
    public void Should_BlockAfterFiveFailuresForFifteenMinutes_When_UsingFakeClock()
    {
        // Arrange
        var clock = new FakeClock();
        var throttle = new LoginThrottleService(clock);
        const string ip = "192.0.2.10";
        const string email = "hr@pravion.example";

        // Act
        for (var i = 0; i < 5; i++)
        {
            throttle.IsBlocked(ip, email).Should().BeFalse();
            throttle.RecordFailure(ip, email);
        }

        // Assert: blocked after 5 failures
        throttle.IsBlocked(ip, email).Should().BeTrue();

        // Advance 14 minutes -> still blocked
        clock.Advance(TimeSpan.FromMinutes(14));
        throttle.IsBlocked(ip, email).Should().BeTrue();

        // Advance past 15 minutes -> unblocked
        clock.Advance(TimeSpan.FromMinutes(2));
        throttle.IsBlocked(ip, email).Should().BeFalse();
    }
}
