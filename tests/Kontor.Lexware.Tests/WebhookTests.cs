using System.Net;
using System.Security.Cryptography;
using System.Text;
using Kontor.Lexware.AspNetCore;
using Kontor.Lexware.Models;
using Kontor.Lexware.Webhooks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kontor.Lexware.Tests;

public sealed class WebhookTests : IDisposable
{
    private const string CompactBody =
        """{"organizationId":"aa93e8a8-2aa3-470b-b914-caad8a255dd8","eventType":"invoice.status.changed","resourceId":"be9475f4-ef80-442b-8ab9-3ab8b1a2aeb9","eventDate":"2026-12-09T10:15:00.000+01:00"}""";

    private readonly RSA _signingKey = RSA.Create(2048);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _signingKey.Dispose();

    private string Sign(string body) =>
        Convert.ToBase64String(_signingKey.SignData(Encoding.UTF8.GetBytes(body), HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1));

    private LexwareWebhookVerifier CreateVerifier() => new(_signingKey.ExportSubjectPublicKeyInfoPem());

    [Fact]
    public void Official_public_key_is_valid_rsa_4096()
    {
        using var verifier = new LexwareWebhookVerifier();
        using var rsa = RSA.Create();
        rsa.ImportFromPem(LexwareWebhookVerifier.LexwarePublicKeyPem);

        Assert.Equal(4096, rsa.KeySize);
        Assert.False(verifier.IsValid(CompactBody, Sign(CompactBody)));
    }

    [Fact]
    public void Accepts_valid_signature_and_parses_event()
    {
        using var verifier = CreateVerifier();

        var evt = verifier.ParseVerified(Encoding.UTF8.GetBytes(CompactBody), Sign(CompactBody));

        Assert.Equal(EventType.InvoiceStatusChanged, evt.EventType);
        Assert.Equal(Guid.Parse("be9475f4-ef80-442b-8ab9-3ab8b1a2aeb9"), evt.ResourceId);
    }

    [Fact]
    public void Accepts_pretty_printed_body_signed_in_compact_form()
    {
        using var verifier = CreateVerifier();
        var pretty = CompactBody.Replace(",", ",\n  ", StringComparison.Ordinal).Replace("{", "{\n  ", StringComparison.Ordinal);

        Assert.True(verifier.IsValid(pretty, Sign(CompactBody)));
    }

    [Fact]
    public void Rejects_tampered_body_and_garbage_signatures()
    {
        using var verifier = CreateVerifier();
        var signature = Sign(CompactBody);
        var tampered = CompactBody.Replace("invoice.status.changed", "invoice.deleted", StringComparison.Ordinal);

        Assert.False(verifier.IsValid(tampered, signature));
        Assert.False(verifier.IsValid(CompactBody, null));
        Assert.False(verifier.IsValid(CompactBody, "not-base64!!"));
        Assert.Throws<LexwareWebhookSignatureException>(() => verifier.ParseVerified(Encoding.UTF8.GetBytes(tampered), signature));
    }

    [Fact]
    public async Task Endpoint_dispatches_verified_events_and_rejects_others()
    {
        var received = new List<LexwareWebhookEvent>();
        using var verifier = CreateVerifier();

        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(verifier);
        builder.Services.AddSingleton(received);
        builder.Services.AddLexwareWebhooks<RecordingHandler>();
        await using var app = builder.Build();
        app.MapLexwareWebhook("/webhooks/lexware");
        await app.StartAsync(Ct);
        using var http = app.GetTestClient();

        using var valid = new StringContent(CompactBody, Encoding.UTF8, "application/json");
        valid.Headers.Add(LexwareWebhookVerifier.SignatureHeader, Sign(CompactBody));
        var ok = await http.PostAsync(new Uri("/webhooks/lexware", UriKind.Relative), valid, Ct);

        using var invalid = new StringContent(CompactBody, Encoding.UTF8, "application/json");
        invalid.Headers.Add(LexwareWebhookVerifier.SignatureHeader, Convert.ToBase64String(new byte[512]));
        var rejected = await http.PostAsync(new Uri("/webhooks/lexware", UriKind.Relative), invalid, Ct);

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        var evt = Assert.Single(received);
        Assert.Equal(EventType.InvoiceStatusChanged, evt.EventType);
    }

    private sealed class RecordingHandler(List<LexwareWebhookEvent> received) : ILexwareWebhookHandler
    {
        public Task HandleAsync(LexwareWebhookEvent webhookEvent, CancellationToken cancellationToken)
        {
            received.Add(webhookEvent);
            return Task.CompletedTask;
        }
    }
}
