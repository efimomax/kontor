using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;

namespace Kontor.Lexware.Http;

/// <summary>
/// Holds one token bucket per API key. Lexware counts requests per key, so every
/// <see cref="HttpClient"/> that uses the same key must share the same limiter.
/// </summary>
public sealed class RateLimiterRegistry : IDisposable
{
    private readonly ConcurrentDictionary<string, RateLimiter> _limiters = new(StringComparer.Ordinal);

    /// <summary>Process-wide registry used when the client is created without dependency injection.</summary>
    public static RateLimiterRegistry Shared { get; } = new();

    /// <summary>Returns the limiter for the given key, creating it on first use.</summary>
    public RateLimiter GetLimiter(string apiKey, double requestsPerSecond)
    {
        ArgumentException.ThrowIfNullOrEmpty(apiKey);
        var key = Fingerprint(apiKey) + "|" + requestsPerSecond.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return _limiters.GetOrAdd(key, static (_, rps) => Create(rps), requestsPerSecond);
    }

    internal static RateLimiter Create(double requestsPerSecond)
    {
        // One token, replenished every 1/rps seconds: requests are spaced evenly,
        // which never crosses the server-side per-second window.
        var period = TimeSpan.FromSeconds(1d / requestsPerSecond);
        return new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
        {
            TokenLimit = 1,
            TokensPerPeriod = 1,
            ReplenishmentPeriod = period,
            QueueLimit = int.MaxValue,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            AutoReplenishment = true,
        });
    }

    private static string Fingerprint(string apiKey)
    {
        // The key itself is never kept as a dictionary key.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(apiKey));
        return Convert.ToHexString(hash);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var limiter in _limiters.Values)
        {
            limiter.Dispose();
        }

        _limiters.Clear();
    }
}
