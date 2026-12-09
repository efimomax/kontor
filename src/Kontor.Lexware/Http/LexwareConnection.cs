using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Kontor.Lexware.Serialization;

namespace Kontor.Lexware.Http;

/// <summary>
/// Thin transport layer: JSON (de)serialization, binary downloads, multipart uploads
/// and translation of error responses into <see cref="LexwareApiException"/>.
/// </summary>
internal sealed class LexwareConnection
{
    private readonly HttpClient _http;

    public LexwareConnection(HttpClient http, Uri appAddress)
    {
        _http = http;
        AppAddress = appAddress;
    }

    public Uri AppAddress { get; }

    public async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return await SendJsonAsync<T>(request, ct).ConfigureAwait(false);
    }

    public async Task<TResponse> PostAsync<TResponse>(string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonBody(body) };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return await SendJsonAsync<TResponse>(request, ct).ConfigureAwait(false);
    }

    public async Task<TResponse> PutAsync<TResponse>(string path, object body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, path) { Content = JsonBody(body) };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return await SendJsonAsync<TResponse>(request, ct).ConfigureAwait(false);
    }

    public async Task DeleteAsync(string path, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        await EnsureSuccessAsync(response, ct).ConfigureAwait(false);
    }

    public async Task<Models.LexwareFile> DownloadAsync(string path, string accept, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Accept.ParseAdd(accept);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        await EnsureSuccessAsync(response, ct).ConfigureAwait(false);

        var bytes = await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"');
        return new Models.LexwareFile(bytes, contentType, fileName);
    }

    public async Task<T> UploadAsync<T>(string path, Stream content, string fileName, string? contentType, IReadOnlyDictionary<string, string> fields, CancellationToken ct)
    {
        // Buffer the stream so a retried request can send the same bytes again.
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct).ConfigureAwait(false);

        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(buffer.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType ?? GuessContentType(fileName));
        form.Add(file, "file", fileName);
        foreach (var (name, value) in fields)
        {
            form.Add(new StringContent(value, Encoding.UTF8), name);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = form };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return await SendJsonAsync<T>(request, ct).ConfigureAwait(false);
    }

    private async Task<T> SendJsonAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        await EnsureSuccessAsync(response, ct).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
        {
            return default!;
        }

        var result = await response.Content.ReadFromJsonAsync<T>(LexwareJson.Options, ct).ConfigureAwait(false);
        return result!;
    }

    private static StringContent JsonBody(object? body)
    {
        var json = body is null ? "{}" : JsonSerializer.Serialize(body, body.GetType(), LexwareJson.Options);
        return new StringContent(json, Encoding.UTF8, "application/json");
    }

    internal static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = response.Content is null
            ? null
            : await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        throw CreateException(response.StatusCode, body);
    }

    internal static LexwareApiException CreateException(HttpStatusCode status, string? body)
    {
        var (message, traceId, issues) = ParseError(body);
        message = string.IsNullOrWhiteSpace(message)
            ? $"Lexware API returned {(int)status} {status}."
            : $"Lexware API returned {(int)status}: {message}";

        if (issues.Count > 0)
        {
            message += " " + string.Join("; ", issues);
        }

        return status switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => new LexwareAuthenticationException(status, message, traceId, issues, body),
            HttpStatusCode.NotFound => new LexwareNotFoundException(status, message, traceId, issues, body),
            HttpStatusCode.Conflict => new LexwareConflictException(status, message, traceId, issues, body),
            HttpStatusCode.TooManyRequests => new LexwareRateLimitException(status, message, traceId, issues, body),
            HttpStatusCode.BadRequest or HttpStatusCode.NotAcceptable or HttpStatusCode.UnprocessableEntity
                => new LexwareValidationException(status, message, traceId, issues, body),
            _ => new LexwareApiException(status, message, traceId, issues, body),
        };
    }

    private static (string? Message, string? TraceId, List<LexwareIssue> Issues) ParseError(string? body)
    {
        var issues = new List<LexwareIssue>();
        if (string.IsNullOrWhiteSpace(body))
        {
            return (null, null, issues);
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return (Truncate(body), null, issues);
            }

            // Legacy format: { "IssueList": [ { i18nKey, source, type, ... } ] }
            if (TryGet(root, "IssueList", out var issueList) && issueList.ValueKind == JsonValueKind.Array)
            {
                foreach (var issue in issueList.EnumerateArray())
                {
                    issues.Add(new LexwareIssue(
                        Key: GetString(issue, "i18nKey"),
                        Field: GetString(issue, "source"),
                        Type: GetString(issue, "type"),
                        Message: null));
                }

                return ("Validation failed.", null, issues);
            }

            // Regular format: { timestamp, status, error, path, traceId, message, details: [...] }
            if (TryGet(root, "details", out var details) && details.ValueKind == JsonValueKind.Array)
            {
                foreach (var detail in details.EnumerateArray())
                {
                    issues.Add(new LexwareIssue(
                        Key: GetString(detail, "violation"),
                        Field: GetString(detail, "field"),
                        Type: null,
                        Message: GetString(detail, "message")));
                }
            }

            var message = GetString(root, "message") ?? GetString(root, "error");
            return (message, GetString(root, "traceId"), issues);
        }
        catch (JsonException)
        {
            return (Truncate(body), null, issues);
        }
    }

    private static bool TryGet(JsonElement element, string name, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? GetString(JsonElement element, string name) =>
        TryGet(element, name, out var value)
            ? value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                _ => value.GetRawText(),
            }
            : null;

    private static string Truncate(string text) => text.Length <= 300 ? text : text[..300] + "…";

    private static string GuessContentType(string fileName) =>
        Path.GetExtension(fileName).ToLower(CultureInfo.InvariantCulture) switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".xml" => "application/xml",
            _ => "application/octet-stream",
        };
}

