using System.Collections.Concurrent;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Services;

/// <summary>
/// Simple in-memory limit per shopper (customer id or IP): protects the free Groq quota from one person (or a bot) using it all.
/// </summary>
public static class RateLimiter
{
    private static readonly ConcurrentDictionary<string, Queue<DateTime>> _hits = new();

    /// <summary>True when the shopper may send another message</summary>
    public static bool Allow(string who, int perMinute, int perDay)
    {
        var now = DateTime.UtcNow;
        var q = _hits.GetOrAdd(who, _ => new Queue<DateTime>());
        lock (q)
        {
            while (q.Count > 0 && now - q.Peek() > TimeSpan.FromDays(1)) q.Dequeue();
            if (q.Count >= perDay || q.Count(t => now - t < TimeSpan.FromMinutes(1)) >= perMinute)
                return false;
            q.Enqueue(now);
        }
        if (_hits.Count > 20000) // keep memory bounded
            foreach (var key in _hits.Where(kv => kv.Value.Count == 0).Select(kv => kv.Key).Take(5000).ToList())
                _hits.TryRemove(key, out _);
        return true;
    }
}
