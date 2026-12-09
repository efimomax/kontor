using System.Net;

namespace Kontor.Lexware;

/// <summary>
/// Error returned by the Lexware Office API. Both error formats used by the API
/// ("legacy" IssueList and "regular" problem object) are mapped onto this type.
/// </summary>
public class LexwareApiException : Exception
{
    /// <summary>Creates an exception without HTTP context.</summary>
    public LexwareApiException(string message)
        : base(message)
    {
    }

    /// <summary>Creates an exception with an inner exception.</summary>
    public LexwareApiException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Creates an exception from an HTTP error response.</summary>
    public LexwareApiException(
        HttpStatusCode statusCode,
        string message,
        string? traceId,
        IReadOnlyList<LexwareIssue> issues,
        string? responseBody)
        : base(message)
    {
        StatusCode = statusCode;
        TraceId = traceId;
        Issues = issues;
        ResponseBody = responseBody;
    }

    /// <summary>HTTP status code, if the error came from a response.</summary>
    public HttpStatusCode? StatusCode { get; }

    /// <summary>Trace id that Lexware support can use to find the request in their logs.</summary>
    public string? TraceId { get; }

    /// <summary>Validation issues reported by the API.</summary>
    public IReadOnlyList<LexwareIssue> Issues { get; } = [];

    /// <summary>Raw response body, for diagnostics.</summary>
    public string? ResponseBody { get; }
}

/// <summary>HTTP 401/403: the API key is missing, invalid, revoked or lacks the required scope.</summary>
public sealed class LexwareAuthenticationException : LexwareApiException
{
    /// <inheritdoc />
    public LexwareAuthenticationException(HttpStatusCode statusCode, string message, string? traceId, IReadOnlyList<LexwareIssue> issues, string? responseBody)
        : base(statusCode, message, traceId, issues, responseBody)
    {
    }
}

/// <summary>HTTP 404: the resource does not exist or is not visible to this API key.</summary>
public sealed class LexwareNotFoundException : LexwareApiException
{
    /// <inheritdoc />
    public LexwareNotFoundException(HttpStatusCode statusCode, string message, string? traceId, IReadOnlyList<LexwareIssue> issues, string? responseBody)
        : base(statusCode, message, traceId, issues, responseBody)
    {
    }
}

/// <summary>
/// HTTP 409: optimistic locking failed (the <c>version</c> sent with PUT is outdated),
/// a duplicate was detected, or a file was requested for a draft voucher.
/// </summary>
public sealed class LexwareConflictException : LexwareApiException
{
    /// <inheritdoc />
    public LexwareConflictException(HttpStatusCode statusCode, string message, string? traceId, IReadOnlyList<LexwareIssue> issues, string? responseBody)
        : base(statusCode, message, traceId, issues, responseBody)
    {
    }
}

/// <summary>HTTP 400/406/422: the request was rejected by validation.</summary>
public sealed class LexwareValidationException : LexwareApiException
{
    /// <inheritdoc />
    public LexwareValidationException(HttpStatusCode statusCode, string message, string? traceId, IReadOnlyList<LexwareIssue> issues, string? responseBody)
        : base(statusCode, message, traceId, issues, responseBody)
    {
    }
}

/// <summary>Rate limit still exceeded after all retries.</summary>
public sealed class LexwareRateLimitException : LexwareApiException
{
    /// <inheritdoc />
    public LexwareRateLimitException(string message)
        : base(message)
    {
    }

    /// <inheritdoc />
    public LexwareRateLimitException(HttpStatusCode statusCode, string message, string? traceId, IReadOnlyList<LexwareIssue> issues, string? responseBody)
        : base(statusCode, message, traceId, issues, responseBody)
    {
    }
}

/// <summary>A single validation problem reported by the API.</summary>
/// <param name="Key">Error code (<c>i18nKey</c> in the legacy format, <c>violation</c> in the regular format).</param>
/// <param name="Field">Property that failed validation, if any.</param>
/// <param name="Type">Error category (legacy format only).</param>
/// <param name="Message">Human-readable explanation (regular format only).</param>
public sealed record LexwareIssue(string? Key, string? Field, string? Type, string? Message)
{
    /// <inheritdoc />
    public override string ToString() =>
        string.Join(" ", new[] { Field, Key, Message }.Where(s => !string.IsNullOrEmpty(s)));
}
