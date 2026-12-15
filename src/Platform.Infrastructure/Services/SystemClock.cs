using Platform.Application.Common.Interfaces;

namespace Platform.Infrastructure.Services;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
