using System.Net;
using System.Text;
using Kontor.Lexware.Http;
using Microsoft.Extensions.Options;

namespace Kontor.Lexware.Tests;

/// <summary>Records requests and replays queued responses.</summary>
internal sealed class FakeHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _responses = new();

    public List<RecordedRequest> Requests { get; } = [];

    public FakeHandler Respond(HttpStatusCode status, string? body = null, string contentType = "application/json")
    {
        _responses.Enqueue(_ => Create(status, body, contentType));
        return this;
    }

    public FakeHandler Respond(Func<HttpRequestMessage, HttpResponseMessage> factory)
    {
        _responses.Enqueue(factory);
        return this;
    }

    public static HttpResponseMessage Create(HttpStatusCode status, string? body, string contentType = "application/json")
    {
        var response = new HttpResponseMessage(status);
        if (body is not null)
        {
            response.Content = new StringContent(body, Encoding.UTF8, contentType);
        }

        return response;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add(new RecordedRequest(request.Method, request.RequestUri!, body, request.Headers.Authorization?.ToString(), request.Headers.Accept.ToString()));
        if (_responses.Count == 0)
        {
            throw new InvalidOperationException($"No response queued for {request.Method} {request.RequestUri}");
        }

        return _responses.Dequeue()(request);
    }
}

internal sealed record RecordedRequest(HttpMethod Method, Uri Uri, string? Body, string? Authorization, string Accept)
{
    public string PathAndQuery => Uri.PathAndQuery;
}

internal static class TestClient
{
    /// <summary>Client with the real pipeline (retry + rate limit) over a fake transport, without waiting.</summary>
    public static LexwareClient Create(FakeHandler handler, int maxRetries = 2, double requestsPerSecond = 1000)
    {
        var options = new LexwareClientOptions
        {
            ApiKey = "test-key-" + Guid.NewGuid().ToString("N"),
            MaxRetries = maxRetries,
            RetryBaseDelay = TimeSpan.FromMilliseconds(1),
            RequestsPerSecond = requestsPerSecond,
        };
        var pipeline = LexwareClient.CreatePipeline(options, new RateLimiterRegistry(), handler);
        var http = new HttpClient(pipeline);
        return new LexwareClient(http, Options.Create(options));
    }
}
