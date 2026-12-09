namespace Kontor.Lexware;

/// <summary>
/// Configuration for <see cref="LexwareClient"/>.
/// </summary>
public sealed class LexwareClientOptions
{
    /// <summary>Default API gateway of the Lexware Office Public API.</summary>
    public static readonly Uri DefaultBaseAddress = new("https://api.lexware.io/");

    /// <summary>Base address of the web application, used for deeplinks.</summary>
    public static readonly Uri DefaultAppAddress = new("https://app.lexware.de/");

    /// <summary>
    /// API key generated in Lexware Office under "Erweiterungen → Public API".
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>API gateway address. Defaults to <see cref="DefaultBaseAddress"/>.</summary>
    public Uri BaseAddress { get; set; } = DefaultBaseAddress;

    /// <summary>Web application address used to build deeplinks.</summary>
    public Uri AppAddress { get; set; } = DefaultAppAddress;

    /// <summary>
    /// Client-side request rate. Lexware allows 2 requests per second per API key
    /// across all endpoints; requests above that are rejected with HTTP 429.
    /// </summary>
    public double RequestsPerSecond { get; set; } = 2;

    /// <summary>
    /// How many times a request is repeated after HTTP 429, gateway rate-limit errors
    /// or transient gateway failures (the latter only for idempotent methods).
    /// </summary>
    public int MaxRetries { get; set; } = 4;

    /// <summary>Base delay for exponential backoff between retries.</summary>
    public TimeSpan RetryBaseDelay { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Overall timeout per HTTP attempt. The gateway itself times out after 30 seconds.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(35);

    /// <summary>Optional product token appended to the User-Agent header.</summary>
    public string? UserAgent { get; set; }

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            throw new InvalidOperationException("LexwareClientOptions.ApiKey is required.");
        }

        if (RequestsPerSecond <= 0)
        {
            throw new InvalidOperationException("LexwareClientOptions.RequestsPerSecond must be positive.");
        }

        if (MaxRetries < 0)
        {
            throw new InvalidOperationException("LexwareClientOptions.MaxRetries must not be negative.");
        }
    }
}
