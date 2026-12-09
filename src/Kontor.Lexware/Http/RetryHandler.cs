using System.Net;

namespace Kontor.Lexware.Http;

/// <summary>
/// Repeats requests that Lexware rejected without performing them (HTTP 429, or the
/// gateway's HTTP 500 "rate limit exceeded"), and transient gateway errors for
/// idempotent methods.
/// </summary>
internal sealed class RetryHandler : DelegatingHandler
{
    private readonly int _maxRetries;
    private readonly TimeSpan _baseDelay;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    public RetryHandler(int maxRetries, TimeSpan baseDelay, Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        _maxRetries = maxRetries;
        _baseDelay = baseDelay;
        _delay = delay ?? Task.Delay;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (attempt >= _maxRetries || !await ShouldRetryAsync(request, response, cancellationToken).ConfigureAwait(false))
            {
                return response;
            }

            var wait = GetRetryAfter(response) ?? Backoff(attempt);
            response.Dispose();
            await _delay(wait, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<bool> ShouldRetryAsync(HttpRequestMessage request, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        switch (response.StatusCode)
        {
            case HttpStatusCode.TooManyRequests:
                // The call was not performed, so retrying is safe for every method.
                return true;

            case HttpStatusCode.InternalServerError:
                // The gateway reports rate limiting as "Internal server error or rate limit exceeded".
                var body = response.Content is null
                    ? string.Empty
                    : await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                return body.Contains("rate limit", StringComparison.OrdinalIgnoreCase);

            case HttpStatusCode.BadGateway:
            case HttpStatusCode.ServiceUnavailable:
            case HttpStatusCode.GatewayTimeout:
                return IsIdempotent(request.Method);

            default:
                return false;
        }
    }

    private static bool IsIdempotent(HttpMethod method) =>
        method == HttpMethod.Get || method == HttpMethod.Put || method == HttpMethod.Delete || method == HttpMethod.Head;

    private static TimeSpan? GetRetryAfter(HttpResponseMessage response)
    {
        var retryAfter = response.Headers.RetryAfter;
        if (retryAfter?.Delta is { } delta)
        {
            return delta;
        }

        if (retryAfter?.Date is { } date)
        {
            var wait = date - DateTimeOffset.UtcNow;
            return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
        }

        return null;
    }

    private TimeSpan Backoff(int attempt)
    {
        var exponential = _baseDelay.TotalMilliseconds * Math.Pow(2, attempt);
#pragma warning disable CA5394 // Jitter does not need a cryptographic generator
        var jitter = Random.Shared.NextDouble() * _baseDelay.TotalMilliseconds * 0.5;
#pragma warning restore CA5394
        return TimeSpan.FromMilliseconds(Math.Min(exponential + jitter, 30_000));
    }
}
