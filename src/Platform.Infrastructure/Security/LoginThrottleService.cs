using System.Collections.Concurrent;
using Platform.Application.Common.Interfaces;

namespace Platform.Infrastructure.Security;

public sealed class LoginThrottleService : ILoginThrottleService
{
    private const int MaxFailures = 5;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly IClock _clock;
    private readonly ConcurrentDictionary<string, AttemptBucket> _buckets = new(StringComparer.Ordinal);

    public LoginThrottleService(IClock clock)
    {
        _clock = clock;
    }

    public bool IsBlocked(string ipAddress, string normalizedEmail)
    {
        var key = BuildKey(ipAddress, normalizedEmail);
        if (!_buckets.TryGetValue(key, out var bucket))
        {
            return false;
        }

        var now = _clock.UtcNow;
        lock (bucket)
        {
            if (bucket.BlockedUntilUtc is DateTime blockedUntil)
            {
                if (now < blockedUntil)
                {
                    return true;
                }

                bucket.BlockedUntilUtc = null;
                bucket.Failures.Clear();
            }

            PruneOld(bucket, now);
            return false;
        }
    }

    public void RecordFailure(string ipAddress, string normalizedEmail)
    {
        var key = BuildKey(ipAddress, normalizedEmail);
        var bucket = _buckets.GetOrAdd(key, _ => new AttemptBucket());
        var now = _clock.UtcNow;

        lock (bucket)
        {
            PruneOld(bucket, now);
            bucket.Failures.Enqueue(now);

            if (bucket.Failures.Count >= MaxFailures)
            {
                bucket.BlockedUntilUtc = now.Add(Window);
            }
        }
    }

    public void Reset(string ipAddress, string normalizedEmail)
    {
        var key = BuildKey(ipAddress, normalizedEmail);
        _buckets.TryRemove(key, out _);
    }

    private static void PruneOld(AttemptBucket bucket, DateTime now)
    {
        var cutoff = now - Window;
        while (bucket.Failures.Count > 0 && bucket.Failures.Peek() < cutoff)
        {
            bucket.Failures.Dequeue();
        }
    }

    private static string BuildKey(string ipAddress, string normalizedEmail) =>
        $"{ipAddress.Trim()}|{normalizedEmail.Trim().ToLowerInvariant()}";

    private sealed class AttemptBucket
    {
        public Queue<DateTime> Failures { get; } = new();
        public DateTime? BlockedUntilUtc { get; set; }
    }
}
