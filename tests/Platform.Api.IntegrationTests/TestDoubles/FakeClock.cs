using Platform.Application.Common.Interfaces;

namespace Platform.Api.IntegrationTests.TestDoubles;

public sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc);

    public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
}
