using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Kontor.Lexware;

/// <summary>
/// Creates clients for individual API keys, e.g. one per customer of a SaaS product.
/// </summary>
public interface ILexwareClientFactory
{
    /// <summary>Creates a client for the given API key. Clients are cheap; do not cache them per request.</summary>
    ILexwareClient Create(string apiKey);
}

/// <summary>Default <see cref="ILexwareClientFactory"/> based on <see cref="IHttpClientFactory"/>.</summary>
public sealed class LexwareClientFactory : ILexwareClientFactory
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly LexwareClientOptions _defaults;

    /// <summary>Creates the factory.</summary>
    public LexwareClientFactory(IHttpClientFactory httpClientFactory, IOptions<LexwareClientOptions> defaults)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        _httpClientFactory = httpClientFactory;
        _defaults = defaults.Value;
    }

    /// <inheritdoc />
    public ILexwareClient Create(string apiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        var options = new LexwareClientOptions
        {
            ApiKey = apiKey,
            BaseAddress = _defaults.BaseAddress,
            AppAddress = _defaults.AppAddress,
            RequestsPerSecond = _defaults.RequestsPerSecond,
            MaxRetries = _defaults.MaxRetries,
            RetryBaseDelay = _defaults.RetryBaseDelay,
            Timeout = _defaults.Timeout,
            UserAgent = _defaults.UserAgent,
        };

        var http = _httpClientFactory.CreateClient(LexwareServiceCollectionExtensions.HttpClientName);
        return new LexwareClient(http, Options.Create(options));
    }
}
