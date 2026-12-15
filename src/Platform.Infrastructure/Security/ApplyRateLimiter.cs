using System.Collections.Concurrent;
using Platform.Application.Common.Interfaces;

namespace Platform.Infrastructure.Security;

public sealed class ApplyRateLimiter : IApplyRateLimiter
{
    private const int MaxRequestsPerWindow = 20;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly IClock _clock;
    private readonly ConcurrentDictionary<string, Queue<DateTime>> _buckets = new(StringComparer.Ordinal);

    public ApplyRateLimiter(IClock clock)
    {
        _clock = clock;
    }

    public bool TryConsume(string ipAddress)
    {
        var key = string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress.Trim();
        var queue = _buckets.GetOrAdd(key, _ => new Queue<DateTime>());
        var now = _clock.UtcNow;
        var cutoff = now - Window;

        lock (queue)
        {
            while (queue.Count > 0 && queue.Peek() < cutoff)
            {
                queue.Dequeue();
            }

            if (queue.Count >= MaxRequestsPerWindow)
            {
                return false;
            }

            queue.Enqueue(now);
            return true;
        }
    }
}
