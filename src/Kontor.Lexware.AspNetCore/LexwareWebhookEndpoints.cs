using Kontor.Lexware.Webhooks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Kontor.Lexware.AspNetCore;

/// <summary>Handles verified Lexware webhook events.</summary>
public interface ILexwareWebhookHandler
{
    /// <summary>
    /// Processes an event. Lexware waits at most 5 seconds for the response; move slow work
    /// to a background queue. Throwing makes the endpoint answer 500 and Lexware retries.
    /// </summary>
    Task HandleAsync(LexwareWebhookEvent webhookEvent, CancellationToken cancellationToken);
}

/// <summary>Endpoint mapping for Lexware webhooks.</summary>
public static class LexwareWebhookEndpoints
{
    /// <summary>
    /// Registers the signature verifier and a scoped <typeparamref name="THandler"/>.
    /// </summary>
    public static IServiceCollection AddLexwareWebhooks<THandler>(this IServiceCollection services)
        where THandler : class, ILexwareWebhookHandler
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<LexwareWebhookVerifier>();
        services.AddScoped<ILexwareWebhookHandler, THandler>();
        return services;
    }

    /// <summary>
    /// Maps a POST endpoint that verifies <c>X-Lxo-Signature</c> and passes the event to
    /// <see cref="ILexwareWebhookHandler"/>. Invalid signatures get 401.
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Services.AddLexwareWebhooks&lt;InvoiceEventsHandler&gt;();
    /// app.MapLexwareWebhook("/webhooks/lexware");
    /// </code>
    /// </example>
    public static RouteHandlerBuilder MapLexwareWebhook(this IEndpointRouteBuilder endpoints, string pattern = "/webhooks/lexware")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints.MapPost(pattern, (Func<HttpContext, Task<IResult>>)HandleAsync)
            .WithName("LexwareWebhook")
            .ExcludeFromDescription();
    }

    /// <summary>
    /// Maps the endpoint with an inline delegate instead of a registered handler.
    /// </summary>
    public static RouteHandlerBuilder MapLexwareWebhook(this IEndpointRouteBuilder endpoints, string pattern, Func<LexwareWebhookEvent, IServiceProvider, CancellationToken, Task> handler)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(handler);
        return endpoints.MapPost(pattern, (Func<HttpContext, Task<IResult>>)(async context =>
            {
                var result = await ReadVerifiedAsync(context).ConfigureAwait(false);
                if (result.Event is null)
                {
                    return result.Error!;
                }

                await handler(result.Event, context.RequestServices, context.RequestAborted).ConfigureAwait(false);
                return Results.Ok();
            }))
            .ExcludeFromDescription();
    }

    private static async Task<IResult> HandleAsync(HttpContext context)
    {
        var result = await ReadVerifiedAsync(context).ConfigureAwait(false);
        if (result.Event is null)
        {
            return result.Error!;
        }

        var handler = context.RequestServices.GetRequiredService<ILexwareWebhookHandler>();
        await handler.HandleAsync(result.Event, context.RequestAborted).ConfigureAwait(false);
        return Results.Ok();
    }

    private static async Task<(LexwareWebhookEvent? Event, IResult? Error)> ReadVerifiedAsync(HttpContext context)
    {
        var verifier = context.RequestServices.GetService<LexwareWebhookVerifier>() ?? DefaultVerifier.Value;
        var logger = context.RequestServices.GetService<ILoggerFactory>()?.CreateLogger("Kontor.Lexware.Webhooks");

        using var buffer = new MemoryStream();
        await context.Request.Body.CopyToAsync(buffer, context.RequestAborted).ConfigureAwait(false);
        var body = buffer.ToArray();
        var signature = context.Request.Headers[LexwareWebhookVerifier.SignatureHeader].ToString();

        if (!verifier.IsValid(body, signature))
        {
            logger?.LogWarning("Rejected Lexware webhook with missing or invalid signature from {RemoteIp}.", context.Connection.RemoteIpAddress);
            return (null, Results.Unauthorized());
        }

        try
        {
            return (LexwareWebhookVerifier.Parse(body), null);
        }
        catch (System.Text.Json.JsonException ex)
        {
            logger?.LogWarning(ex, "Lexware webhook body could not be parsed.");
            return (null, Results.BadRequest());
        }
    }

    private static readonly Lazy<LexwareWebhookVerifier> DefaultVerifier = new(() => new LexwareWebhookVerifier());
}
