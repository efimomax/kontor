using System.Diagnostics;
using System.Net;
using Kontor.Lexware.Http;
using Kontor.Lexware.Models;

namespace Kontor.Lexware.Tests;

public class ResilienceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Retries_after_429_for_post()
    {
        var handler = new FakeHandler()
            .Respond(HttpStatusCode.TooManyRequests, """{ "message": "Rate limit exceeded" }""")
            .Respond(HttpStatusCode.Created, $$"""{ "id": "{{Guid.NewGuid()}}", "version": 0 }""");
        using var client = TestClient.Create(handler);

        await client.Contacts.CreateAsync(Contact.CompanyCustomer("Muster GmbH"), Ct);

        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(handler.Requests[0].Body, handler.Requests[1].Body);
    }

    [Fact]
    public async Task Retries_gateway_rate_limit_500()
    {
        var handler = new FakeHandler()
            .Respond(HttpStatusCode.InternalServerError, """{ "message": "Internal server error or rate limit exceeded" }""")
            .Respond(HttpStatusCode.OK, "[]");
        using var client = TestClient.Create(handler);

        var countries = await client.Settings.GetCountriesAsync(Ct);

        Assert.Empty(countries);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task Does_not_retry_real_500()
    {
        var handler = new FakeHandler().Respond(HttpStatusCode.InternalServerError, """{ "message": "Something broke", "traceId": "abc123" }""");
        using var client = TestClient.Create(handler);

        var ex = await Assert.ThrowsAsync<LexwareApiException>(() => client.Settings.GetCountriesAsync(Ct));

        Assert.Single(handler.Requests);
        Assert.Equal("abc123", ex.TraceId);
    }

    [Fact]
    public async Task Retries_503_for_get_but_not_for_post()
    {
        var getHandler = new FakeHandler()
            .Respond(HttpStatusCode.ServiceUnavailable)
            .Respond(HttpStatusCode.OK, "[]");
        using (var client = TestClient.Create(getHandler))
        {
            await client.Settings.GetPrintLayoutsAsync(Ct);
        }

        Assert.Equal(2, getHandler.Requests.Count);

        var postHandler = new FakeHandler().Respond(HttpStatusCode.ServiceUnavailable);
        using (var client = TestClient.Create(postHandler))
        {
            await Assert.ThrowsAsync<LexwareApiException>(() => client.Invoices.CreateAsync(new Invoice(), cancellationToken: Ct));
        }

        Assert.Single(postHandler.Requests);
    }

    [Fact]
    public async Task Gives_up_after_max_retries()
    {
        var handler = new FakeHandler();
        for (var i = 0; i < 5; i++)
        {
            handler.Respond(HttpStatusCode.TooManyRequests);
        }

        using var client = TestClient.Create(handler, maxRetries: 2);

        await Assert.ThrowsAsync<LexwareRateLimitException>(() => client.Settings.GetProfileAsync(Ct));
        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public async Task Rate_limiter_spaces_requests()
    {
        var handler = new FakeHandler();
        for (var i = 0; i < 6; i++)
        {
            handler.Respond(HttpStatusCode.OK, "[]");
        }

        using var client = TestClient.Create(handler, requestsPerSecond: 20); // one request every 50 ms
        var sw = Stopwatch.StartNew();
        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => client.Settings.GetCountriesAsync(Ct)));
        sw.Stop();

        // First request is immediate, the next five wait ~50 ms each.
        Assert.True(sw.ElapsedMilliseconds >= 200, $"Expected throttling, took {sw.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Registry_keeps_one_limiter_per_key()
    {
        using var registry = new RateLimiterRegistry();

        var a1 = registry.GetLimiter("key-a", 2);
        var a2 = registry.GetLimiter("key-a", 2);
        var b = registry.GetLimiter("key-b", 2);

        Assert.Same(a1, a2);
        Assert.NotSame(a1, b);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, typeof(LexwareAuthenticationException))]
    [InlineData(HttpStatusCode.NotFound, typeof(LexwareNotFoundException))]
    [InlineData(HttpStatusCode.Conflict, typeof(LexwareConflictException))]
    [InlineData(HttpStatusCode.BadRequest, typeof(LexwareValidationException))]
    [InlineData(HttpStatusCode.NotAcceptable, typeof(LexwareValidationException))]
    public async Task Maps_status_codes_to_exceptions(HttpStatusCode status, Type expected)
    {
        var handler = new FakeHandler().Respond(status, """{ "message": "nope" }""");
        using var client = TestClient.Create(handler);

        var ex = await Assert.ThrowsAnyAsync<LexwareApiException>(() => client.Contacts.GetAsync(Guid.NewGuid(), Ct));

        Assert.IsType(expected, ex);
        Assert.Equal(status, ex.StatusCode);
    }

    [Fact]
    public void Parses_legacy_issue_list()
    {
        const string body = """
            { "IssueList": [
                { "i18nKey": "missing_entity", "source": "company.name", "type": "validation_failure", "additionalData": null, "args": null },
                { "i18nKey": "invalid_value", "source": "addresses.billing[0].countryCode", "type": "validation_failure" }
            ] }
            """;

        var ex = LexwareConnection.CreateException(HttpStatusCode.BadRequest, body);

        Assert.IsType<LexwareValidationException>(ex);
        Assert.Equal(2, ex.Issues.Count);
        Assert.Equal("company.name", ex.Issues[0].Field);
        Assert.Equal("missing_entity", ex.Issues[0].Key);
        Assert.Contains("addresses.billing[0].countryCode", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parses_regular_error_with_details()
    {
        const string body = """
            {
              "timestamp": "2026-12-09T10:15:00.000+01:00",
              "status": 406,
              "error": "Not Acceptable",
              "path": "/v1/invoices",
              "traceId": "90d78d0777be",
              "message": "Validation failed for request.",
              "details": [ { "violation": "NOTNULL", "field": "lineItems[0].unitPrice.taxRatePercentage", "message": "darf nicht leer sein" } ]
            }
            """;

        var ex = LexwareConnection.CreateException(HttpStatusCode.NotAcceptable, body);

        Assert.Equal("90d78d0777be", ex.TraceId);
        var issue = Assert.Single(ex.Issues);
        Assert.Equal("NOTNULL", issue.Key);
        Assert.Equal("lineItems[0].unitPrice.taxRatePercentage", issue.Field);
        Assert.Contains("Validation failed for request.", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Handles_non_json_error_body()
    {
        var ex = LexwareConnection.CreateException(HttpStatusCode.BadGateway, "<html>Bad Gateway</html>");

        Assert.Equal(HttpStatusCode.BadGateway, ex.StatusCode);
        Assert.Contains("Bad Gateway", ex.Message, StringComparison.Ordinal);
    }
}
