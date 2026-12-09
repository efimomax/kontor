namespace Kontor.Lexware.Http;

/// <summary>
/// Waits for a token before every HTTP attempt. The limiter is chosen by the
/// bearer token of the request, so one handler pipeline can serve many API keys
/// (multi-tenant use) while each key keeps its own 2 requests/second budget.
/// </summary>
internal sealed class RateLimitingHandler : DelegatingHandler
{
    private readonly RateLimiterRegistry _registry;
    private readonly double _requestsPerSecond;

    public RateLimitingHandler(RateLimiterRegistry registry, double requestsPerSecond)
    {
        _registry = registry;
        _requestsPerSecond = requestsPerSecond;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var apiKey = request.Headers.Authorization?.Parameter;
        if (string.IsNullOrEmpty(apiKey))
        {
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var limiter = _registry.GetLimiter(apiKey, _requestsPerSecond);
        using var lease = await limiter.AcquireAsync(1, cancellationToken).ConfigureAwait(false);
        if (!lease.IsAcquired)
        {
            throw new LexwareRateLimitException("Client-side rate limiter rejected the request.");
        }

        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
