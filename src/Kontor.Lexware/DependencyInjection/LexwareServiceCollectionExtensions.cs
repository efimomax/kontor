using Kontor.Lexware.Http;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registration of the Lexware Office client.</summary>
public static class LexwareServiceCollectionExtensions
{
    /// <summary>Name of the HTTP client used by Kontor.Lexware.</summary>
    public const string HttpClientName = "Kontor.Lexware";

    /// <summary>
    /// Registers <see cref="Kontor.Lexware.ILexwareClient"/> for a single API key, plus
    /// <see cref="Kontor.Lexware.ILexwareClientFactory"/> for multi-tenant scenarios.
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Services.AddLexwareClient(o => o.ApiKey = builder.Configuration["Lexware:ApiKey"]!);
    /// </code>
    /// </example>
    public static IHttpClientBuilder AddLexwareClient(this IServiceCollection services, Action<Kontor.Lexware.LexwareClientOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.Configure(configure);
        services.TryAddSingleton<RateLimiterRegistry>();
        services.TryAddSingleton<Kontor.Lexware.ILexwareClientFactory, Kontor.Lexware.LexwareClientFactory>();

        var builder = services.AddHttpClient<Kontor.Lexware.ILexwareClient, Kontor.Lexware.LexwareClient>(HttpClientName);
        AddHandlers(builder);
        return builder;
    }

    /// <summary>
    /// Registers only <see cref="Kontor.Lexware.ILexwareClientFactory"/>: one client per tenant
    /// API key, sharing connection pooling and keeping a separate rate limit per key.
    /// </summary>
    public static IHttpClientBuilder AddLexwareClientFactory(this IServiceCollection services, Action<Kontor.Lexware.LexwareClientOptions>? configureDefaults = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.Configure<Kontor.Lexware.LexwareClientOptions>(o => configureDefaults?.Invoke(o));
        services.TryAddSingleton<RateLimiterRegistry>();
        services.TryAddSingleton<Kontor.Lexware.ILexwareClientFactory, Kontor.Lexware.LexwareClientFactory>();

        var builder = services.AddHttpClient(HttpClientName);
        AddHandlers(builder);
        return builder;
    }

    private static void AddHandlers(IHttpClientBuilder builder)
    {
        builder.AddHttpMessageHandler(sp =>
        {
            var o = sp.GetRequiredService<IOptions<Kontor.Lexware.LexwareClientOptions>>().Value;
            return new RetryHandler(o.MaxRetries, o.RetryBaseDelay);
        });
        builder.AddHttpMessageHandler(sp =>
        {
            var o = sp.GetRequiredService<IOptions<Kontor.Lexware.LexwareClientOptions>>().Value;
            return new RateLimitingHandler(sp.GetRequiredService<RateLimiterRegistry>(), o.RequestsPerSecond);
        });
    }
}
