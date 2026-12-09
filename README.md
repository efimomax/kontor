# Kontor.Lexware

**English** · [Deutsch](https://github.com/efimomax/kontor/blob/main/README.de.md) · [Русский](https://github.com/efimomax/kontor/blob/main/README.ru.md)

Typed .NET client for the **Lexware Office Public API** (formerly lexoffice), with an ASP.NET Core webhook endpoint and an MCP server.

[![CI](https://github.com/efimomax/kontor/actions/workflows/ci.yml/badge.svg)](https://github.com/efimomax/kontor/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Kontor.Lexware.svg)](https://www.nuget.org/packages/Kontor.Lexware)

| Package | What it does |
|---|---|
| `Kontor.Lexware` | API client: contacts, articles, invoices, credit notes, quotations, order confirmations, delivery notes, dunnings, down payment invoices, bookkeeping vouchers, voucher list, files, payments, event subscriptions, recurring templates, profile and reference data |
| `Kontor.Lexware.AspNetCore` | Minimal API endpoint for webhooks with RSA-SHA512 signature verification |
| `Kontor.Lexware.Mcp` | Local MCP server (stdio): receivables, contacts, payments and invoice drafts for any MCP client |

Targets .NET 8 and .NET 10. Uses the current gateway `https://api.lexware.io`.

> Unofficial project. Not affiliated with, endorsed by or supported by Haufe-Lexware GmbH & Co. KG. "Lexware" is a trademark of its owner.

## How it works

![How Kontor.Lexware works: requests, webhooks and typical use cases](https://raw.githubusercontent.com/efimomax/kontor/main/docs/architecture.en.png)

## Why

- **Rate limiting built in.** Lexware allows 2 requests per second per API key and rejects everything above that with HTTP 429. Kontor spaces requests with a token bucket shared by every client that uses the same key, so parallel code does not trip the limit.
- **Retries that are safe.** HTTP 429 and the gateway's "rate limit exceeded" 500 are retried for all methods (the call was not performed). 502/503/504 are retried only for GET, PUT and DELETE.
- **Both error formats understood.** The legacy `IssueList` format and the newer problem format are mapped to one exception hierarchy with field-level issues and the `traceId` for Lexware support.
- **Forward compatible enums.** Tax types, statuses and event types are string-backed values: an unknown value from the API is kept, not turned into a deserialization error.
- **Optimistic locking helper.** `ModifyAsync` reloads and reapplies your change on HTTP 409.
- **Multi-tenant.** `ILexwareClientFactory` creates clients per customer API key on top of `IHttpClientFactory`, each with its own rate-limit budget.
- **Webhooks verified.** The official public key is embedded; signature checks work on the raw body and on re-formatted JSON.

## Install

```bash
dotnet add package Kontor.Lexware --prerelease
dotnet add package Kontor.Lexware.AspNetCore --prerelease   # webhooks
```

Create an API key in Lexware Office under *Erweiterungen → Public API* (available from the XL plan).

## Quick start

```csharp
using Kontor.Lexware;
using Kontor.Lexware.Models;
using Kontor.Lexware.Resources;

using var lexware = new LexwareClient(Environment.GetEnvironmentVariable("LEXWARE_API_KEY")!);

var profile = await lexware.Settings.GetProfileAsync();

// Create a customer
var customer = Contact.CompanyCustomer("Muster GmbH");
customer.Addresses = new() { Billing = [new() { Street = "Hauptstraße 1", Zip = "57299", City = "Burbach", CountryCode = "DE" }] };
var created = await lexware.Contacts.CreateAsync(customer);

// Create an invoice draft
var invoice = new Invoice
{
    VoucherDate = DateTimeOffset.Now,
    Address = VoucherAddress.ForContact(created.Id),
    TaxConditions = new() { TaxType = TaxType.Net },
    ShippingConditions = ShippingConditions.ServiceBetween(new(2026, 11, 1, 0, 0, 0, TimeSpan.FromHours(1)), new(2026, 11, 30, 0, 0, 0, TimeSpan.FromHours(1))),
    PaymentConditions = PaymentConditions.DueIn(14),
};
invoice.LineItems.Add(LineItem.CustomNet("Softwareentwicklung", 32, "Stunde", 95m, 19));

var draft = await lexware.Invoices.CreateAsync(invoice);                 // draft
// var open = await lexware.Invoices.CreateAsync(invoice, CreateOptions.Finalized);

Console.WriteLine(lexware.Invoices.GetEditUrl(draft.Id));               // open in the web app
```

### Open receivables

```csharp
await foreach (var item in lexware.VoucherList.EnumerateOpenInvoicesAsync())
{
    Console.WriteLine($"{item.VoucherNumber} {item.ContactName} {item.OpenAmount:N2} due {item.DueDate:d}");
}
```

### Filtering the voucher list

```csharp
var query = new VoucherListQuery
{
    VoucherDateFrom = new DateOnly(2026, 1, 1),
    VoucherDateTo = new DateOnly(2026, 12, 31),
    Sort = "voucherDate,DESC",
};
query.VoucherTypes.Add(VoucherType.Invoice);
query.VoucherStatuses.Add(VoucherStatus.Overdue);

var page = await lexware.VoucherList.ListAsync(query, new PageRequest(0, 100));
```

### XRechnung

```csharp
invoice.XRechnung = new() { BuyerReference = "04011000-1234512345-35" };  // Leitweg-ID
var id = (await lexware.Invoices.CreateAsync(invoice, CreateOptions.Finalized)).Id;

var xml = await lexware.Invoices.DownloadXmlAsync(id);   // the legally valid e-invoice
```

### Incoming invoices

```csharp
await using var pdf = File.OpenRead("eingangsrechnung.pdf");
var upload = await lexware.Files.UploadVoucherAsync(pdf, "eingangsrechnung.pdf");
// Lexware creates a voucher in status "Zu prüfen" (to review): upload.VoucherId
```

### Concurrent updates

```csharp
await lexware.Contacts.ModifyAsync(contactId, c => c.Note = "Zahlt immer pünktlich");
```

### Errors

```csharp
try
{
    await lexware.Invoices.CreateAsync(invoice);
}
catch (LexwareValidationException ex)
{
    foreach (var issue in ex.Issues)
        Console.WriteLine($"{issue.Field}: {issue.Key} {issue.Message}");
}
catch (LexwareConflictException) { /* outdated version or draft without document */ }
catch (LexwareApiException ex) { Console.WriteLine($"{ex.StatusCode} trace {ex.TraceId}"); }
```

## Dependency injection

```csharp
builder.Services.AddLexwareClient(o =>
{
    o.ApiKey = builder.Configuration["Lexware:ApiKey"]!;
    o.UserAgent = "MyApp/1.0";
});

// inject ILexwareClient
```

Several Lexware accounts (e.g. one per tenant of your SaaS):

```csharp
builder.Services.AddLexwareClientFactory();

app.MapGet("/tenants/{id}/receivables", async (string id, ILexwareClientFactory factory, ITenantStore tenants) =>
{
    var lexware = factory.Create(await tenants.GetLexwareKeyAsync(id));
    return await lexware.VoucherList.ListAsync();
});
```

## Webhooks

```csharp
builder.Services.AddLexwareWebhooks<LexwareEvents>();
app.MapLexwareWebhook("/webhooks/lexware");

public sealed class LexwareEvents(ILexwareClient lexware) : ILexwareWebhookHandler
{
    public async Task HandleAsync(LexwareWebhookEvent e, CancellationToken ct)
    {
        if (e.EventType == EventType.PaymentChanged)
        {
            var payment = await lexware.Payments.GetAsync(e.ResourceId, ct);
            // mark order as paid ...
        }
    }
}
```

Register the endpoint once (idempotent):

```csharp
await lexware.EventSubscriptions.EnsureAsync(
    new Uri("https://example.org/webhooks/lexware"),
    [EventType.InvoiceStatusChanged, EventType.PaymentChanged]);
```

Lexware waits at most 5 seconds for an answer and retries failed deliveries, so keep the handler short and queue longer work.

## MCP server

Gives any MCP client access to questions such as *"Which invoices are overdue and by how much?"* or *"Prepare an invoice for Muster GmbH: 32 hours development at 95 €"*.

```bash
dotnet tool install -g Kontor.Lexware.Mcp --prerelease
```

Client configuration:

```json
{
  "mcpServers": {
    "lexware": {
      "command": "kontor-lexware-mcp",
      "env": { "LEXWARE_API_KEY": "..." }
    }
  }
}
```

| Tool | Access |
|---|---|
| `lexware_profile`, `lexware_search_contacts`, `lexware_get_contact`, `lexware_search_articles` | read |
| `lexware_list_vouchers`, `lexware_open_invoices`, `lexware_get_invoice`, `lexware_payment_status` | read |
| `lexware_download_document` | saves PDF/XML to `LEXWARE_DOWNLOAD_DIR` |
| `lexware_create_contact`, `lexware_create_invoice_draft` | write |

Invoices are **only created as drafts**; a person finalizes them in Lexware Office, because finalizing assigns a legally binding invoice number. Set `LEXWARE_MCP_READONLY=true` to remove the write tools entirely.

## Configuration

| Option | Default | |
|---|---|---|
| `ApiKey` | — | required |
| `BaseAddress` | `https://api.lexware.io/` | |
| `RequestsPerSecond` | `2` | per API key, shared across clients |
| `MaxRetries` | `4` | |
| `RetryBaseDelay` | `1s` | exponential with jitter, `Retry-After` wins |
| `Timeout` | `35s` | gateway times out after 30 s |

## Building

```bash
dotnet build
dotnet test
dotnet pack -c Release -o artifacts
```

## Roadmap

- `Kontor.SevDesk` — the same approach for sevDesk
- `Kontor.Accounting` — a shared abstraction over both, for software that has to support either accounting system

## License

MIT
