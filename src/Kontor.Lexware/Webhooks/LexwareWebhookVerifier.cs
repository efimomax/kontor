using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Kontor.Lexware.Serialization;

namespace Kontor.Lexware.Webhooks;

/// <summary>
/// Verifies the <c>X-Lxo-Signature</c> header of incoming Lexware webhooks
/// (RSA, SHA-512, PKCS#1 v1.5, base64) and parses the event.
/// </summary>
public sealed class LexwareWebhookVerifier : IDisposable
{
    /// <summary>Header that carries the signature.</summary>
    public const string SignatureHeader = "X-Lxo-Signature";

    /// <summary>
    /// Public key published by Lexware at
    /// <c>https://developers.lexware.io/webhookSignature/public/public_key.pub</c>.
    /// </summary>
    public const string LexwarePublicKeyPem = """
        -----BEGIN PUBLIC KEY-----
        MIICIjANBgkqhkiG9w0BAQEFAAOCAg8AMIICCgKCAgEAtCkZXZqT2zFRmA83KsBC
        tQSv9t+AaWiZpRWvzE4wiQEh0aHzNYkT/DlP419pngqoLxnqW9SsgWfKOG3utoEV
        z+Lru9odZntW/n/yaRK3f0AcMtuWs/Z1PZ4BbN/RlFYyqlPg0VfuAvZMAa+J9WAl
        Fuy0T4Y0EdO0d+EL8BpzSLqj3XLI+YuK4hUhlTOxHmdDtNUkugnT9b9khb+oPDmB
        3yxRP6Rmo2qo6waSc+pihCdOiZKzwA4fA1HT8DM54OaNQ4qd9NRf5uECijFlpQu6
        vZdW7Z+LZ8HTgGQVSsJdCzUtM1wiWOERrHvd8IpBMvUAvGM/qaJnAmwsEr4J/El4
        yCmur8wwYBtSUH0Xue42YysdmSS0pOMMUAAvr70HQMDHagYkErMtu6FAyAmPz8p/
        tAqJJpwAhxITbnc5WsmZOu0Ke255nXQ/2Go1TKv+45mSb7RLsvpmhVZ4nFByFt24
        vG6IwNReuLhJJL468jrdTpxyZRn0QqkxiQV7jDd9Dp1NVd/W3+n86Aos9LnJa+ut
        kN+jOOWmJdJjnQetJlbDVg3ex+XHVmCjiRYggCGPlpXVJwdEUNGzxhPGKjxmeiQT
        ahwFA9iHtwBw7yK5VfM/hA+JeF2FXYhTdehfClAQt1YCYXkgUEFxm9idRdBoCY6U
        bmFUXQLdi7tZyDor8Rxoq2MCAwEAAQ==
        -----END PUBLIC KEY-----
        """;

    private readonly RSA _rsa;

    /// <summary>Creates a verifier with the official Lexware public key.</summary>
    public LexwareWebhookVerifier()
        : this(LexwarePublicKeyPem)
    {
    }

    /// <summary>Creates a verifier with a custom PEM public key (e.g. for tests or key rotation).</summary>
    public LexwareWebhookVerifier(string publicKeyPem)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(publicKeyPem);
        _rsa = RSA.Create();
        _rsa.ImportFromPem(publicKeyPem);
    }

    /// <summary>
    /// Checks the signature against the raw request body. If the raw bytes do not match,
    /// the body is compacted (insignificant whitespace removed) and checked again, because
    /// Lexware signs the JSON without whitespace and line breaks.
    /// </summary>
    /// <param name="body">Raw request body.</param>
    /// <param name="signatureBase64">Value of the <c>X-Lxo-Signature</c> header.</param>
    public bool IsValid(ReadOnlySpan<byte> body, string? signatureBase64)
    {
        if (string.IsNullOrWhiteSpace(signatureBase64))
        {
            return false;
        }

        byte[] signature;
        try
        {
            signature = Convert.FromBase64String(signatureBase64.Trim());
        }
        catch (FormatException)
        {
            return false;
        }

        if (Verify(body, signature))
        {
            return true;
        }

        var compact = Compact(body);
        return compact is not null && Verify(compact, signature);
    }

    /// <summary>Checks the signature of a body given as string.</summary>
    public bool IsValid(string body, string? signatureBase64)
    {
        ArgumentNullException.ThrowIfNull(body);
        return IsValid(Encoding.UTF8.GetBytes(body), signatureBase64);
    }

    /// <summary>Verifies and parses an event. Throws if the signature is invalid.</summary>
    /// <exception cref="LexwareWebhookSignatureException">Signature missing or invalid.</exception>
    public LexwareWebhookEvent ParseVerified(ReadOnlySpan<byte> body, string? signatureBase64)
    {
        if (!IsValid(body, signatureBase64))
        {
            throw new LexwareWebhookSignatureException("Lexware webhook signature is missing or invalid.");
        }

        return Parse(body);
    }

    /// <summary>Parses an event without checking the signature.</summary>
    public static LexwareWebhookEvent Parse(ReadOnlySpan<byte> body) =>
        JsonSerializer.Deserialize<LexwareWebhookEvent>(body, LexwareJson.Options)
        ?? throw new JsonException("Empty webhook body.");

    private bool Verify(ReadOnlySpan<byte> data, byte[] signature) =>
        _rsa.VerifyData(data, signature, HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1);

    private static byte[]? Compact(ReadOnlySpan<byte> body)
    {
        try
        {
            var reader = new Utf8JsonReader(body);
            using var doc = JsonDocument.ParseValue(ref reader);
            using var buffer = new MemoryStream();
            using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = false, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            {
                doc.WriteTo(writer);
            }

            return buffer.ToArray();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public void Dispose() => _rsa.Dispose();
}

/// <summary>Event delivered by Lexware to a webhook endpoint.</summary>
public sealed class LexwareWebhookEvent
{
    /// <summary>Organization the event belongs to.</summary>
    public Guid OrganizationId { get; set; }

    /// <summary>Event type, e.g. <c>invoice.status.changed</c>.</summary>
    public Models.EventType EventType { get; set; }

    /// <summary>Id of the changed resource. Load it via the matching resource client.</summary>
    public Guid ResourceId { get; set; }

    /// <summary>When the event happened.</summary>
    public DateTimeOffset EventDate { get; set; }
}

/// <summary>Thrown when a webhook signature cannot be verified.</summary>
public sealed class LexwareWebhookSignatureException : Exception
{
    /// <inheritdoc />
    public LexwareWebhookSignatureException(string message)
        : base(message)
    {
    }
}
