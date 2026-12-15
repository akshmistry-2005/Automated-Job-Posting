using FluentAssertions;
using Platform.Api.IntegrationTests.TestDoubles;
using Platform.Infrastructure.Security;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class ApplyRateLimiterTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-API-13")]
    [Trait("Requirement", "FR-API-08")]
    public void Should_AllowTwentyAndBlockTwentyFirstWithinFifteenMinutes_When_UsingFakeClock()
    {
        // Arrange
        var clock = new FakeClock();
        var limiter = new ApplyRateLimiter(clock);
        const string ip = "198.51.100.77";

        // Act
        for (var i = 0; i < 20; i++)
        {
            limiter.TryConsume(ip).Should().BeTrue();
        }

        // 21st within 15 minutes -> blocked
        limiter.TryConsume(ip).Should().BeFalse();

        // Advance 16 minutes -> allowed again
        clock.Advance(TimeSpan.FromMinutes(16));
        limiter.TryConsume(ip).Should().BeTrue();
    }
}
