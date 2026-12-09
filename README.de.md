# Kontor.Lexware

[English](README.md) · **Deutsch** · [Русский](README.ru.md)

Typisierter .NET-Client für die **Lexware Office Public API** (ehemals lexoffice), mit einem ASP.NET-Core-Endpunkt für Webhooks und einem MCP-Server.

[![CI](https://github.com/efimomax/kontor/actions/workflows/ci.yml/badge.svg)](https://github.com/efimomax/kontor/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Kontor.Lexware.svg)](https://www.nuget.org/packages/Kontor.Lexware)

| Paket | Aufgabe |
|---|---|
| `Kontor.Lexware` | API-Client: Kontakte, Artikel, Rechnungen, Gutschriften, Angebote, Auftragsbestätigungen, Lieferscheine, Mahnungen, Abschlagsrechnungen, Belege, Belegliste, Dateien, Zahlungen, Event-Abonnements, Serienvorlagen, Profil und Stammdaten |
| `Kontor.Lexware.AspNetCore` | Minimal-API-Endpunkt für Webhooks mit Prüfung der RSA-SHA512-Signatur |
| `Kontor.Lexware.Mcp` | Lokaler MCP-Server (stdio): offene Posten, Kontakte, Zahlungen und Rechnungsentwürfe für jeden MCP-Client |

Unterstützt .NET 8 und .NET 10. Verwendet das aktuelle Gateway `https://api.lexware.io`.

> Inoffizielles Projekt. Keine Verbindung zur Haufe-Lexware GmbH & Co. KG, nicht von ihr unterstützt oder empfohlen. „Lexware“ ist eine Marke ihres Inhabers.

## So funktioniert es

![So funktioniert Kontor.Lexware: Anfragen, Webhooks und typische Anwendungsfälle](https://raw.githubusercontent.com/efimomax/kontor/main/docs/architecture.de.png)

## Warum

- **Drosselung eingebaut.** Lexware erlaubt 2 Anfragen pro Sekunde je API-Schlüssel und lehnt alles darüber mit HTTP 429 ab. Kontor verteilt Anfragen über einen Token-Bucket, den sich alle Clients mit demselben Schlüssel teilen – paralleler Code reißt das Limit nicht.
- **Sichere Wiederholungen.** HTTP 429 und die 500 „rate limit exceeded“ des Gateways werden für alle Methoden wiederholt (die Anfrage wurde nicht ausgeführt). 502/503/504 nur für GET, PUT und DELETE.
- **Beide Fehlerformate verstanden.** Das ältere `IssueList`-Format und das neuere Problem-Format landen in einer Exception-Hierarchie mit Feldfehlern und der `traceId` für den Lexware-Support.
- **Zukunftssichere Enums.** Steuerarten, Status und Event-Typen sind String-basierte Werte: Ein unbekannter Wert der API bleibt erhalten und führt nicht zu einem Deserialisierungsfehler.
- **Hilfe bei optimistischem Locking.** `ModifyAsync` lädt bei HTTP 409 neu und wendet Ihre Änderung erneut an.
- **Mandantenfähig.** `ILexwareClientFactory` erstellt Clients je Kunden-API-Schlüssel auf Basis von `IHttpClientFactory`, jeweils mit eigenem Limit.
- **Geprüfte Webhooks.** Der offizielle öffentliche Schlüssel ist eingebettet; die Signaturprüfung funktioniert mit dem Roh-Body und mit neu formatiertem JSON.

## Installation

```bash
dotnet add package Kontor.Lexware --prerelease
dotnet add package Kontor.Lexware.AspNetCore --prerelease   # webhooks
```

Den API-Schlüssel erstellen Sie in Lexware Office unter *Erweiterungen → Public API* (ab Version XL).

## Schnellstart

```csharp
using Kontor.Lexware;
using Kontor.Lexware.Models;
using Kontor.Lexware.Resources;

using var lexware = new LexwareClient(Environment.GetEnvironmentVariable("LEXWARE_API_KEY")!);

var profile = await lexware.Settings.GetProfileAsync();

// Kunden anlegen
var customer = Contact.CompanyCustomer("Muster GmbH");
customer.Addresses = new() { Billing = [new() { Street = "Hauptstraße 1", Zip = "57299", City = "Burbach", CountryCode = "DE" }] };
var created = await lexware.Contacts.CreateAsync(customer);

// Rechnungsentwurf anlegen
var invoice = new Invoice
{
    VoucherDate = DateTimeOffset.Now,
    Address = VoucherAddress.ForContact(created.Id),
    TaxConditions = new() { TaxType = TaxType.Net },
    ShippingConditions = ShippingConditions.ServiceBetween(new(2026, 11, 1, 0, 0, 0, TimeSpan.FromHours(1)), new(2026, 11, 30, 0, 0, 0, TimeSpan.FromHours(1))),
    PaymentConditions = PaymentConditions.DueIn(14),
};
invoice.LineItems.Add(LineItem.CustomNet("Softwareentwicklung", 32, "Stunde", 95m, 19));

var draft = await lexware.Invoices.CreateAsync(invoice);                 // Entwurf
// var open = await lexware.Invoices.CreateAsync(invoice, CreateOptions.Finalized);

Console.WriteLine(lexware.Invoices.GetEditUrl(draft.Id));               // in der Web-App öffnen
```

### Offene Posten

```csharp
await foreach (var item in lexware.VoucherList.EnumerateOpenInvoicesAsync())
{
    Console.WriteLine($"{item.VoucherNumber} {item.ContactName} {item.OpenAmount:N2} fällig {item.DueDate:d}");
}
```

### Belegliste filtern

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

var xml = await lexware.Invoices.DownloadXmlAsync(id);   // die rechtsgültige E-Rechnung
```

### Eingangsrechnungen

```csharp
await using var pdf = File.OpenRead("eingangsrechnung.pdf");
var upload = await lexware.Files.UploadVoucherAsync(pdf, "eingangsrechnung.pdf");
// Lexware legt einen Beleg im Status „Zu prüfen“ an: upload.VoucherId
```

### Gleichzeitige Änderungen

```csharp
await lexware.Contacts.ModifyAsync(contactId, c => c.Note = "Zahlt immer pünktlich");
```

### Fehler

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
catch (LexwareConflictException) { /* veraltete Version oder Entwurf ohne Dokument */ }
catch (LexwareApiException ex) { Console.WriteLine($"{ex.StatusCode} trace {ex.TraceId}"); }
```

## Dependency Injection

```csharp
builder.Services.AddLexwareClient(o =>
{
    o.ApiKey = builder.Configuration["Lexware:ApiKey"]!;
    o.UserAgent = "MyApp/1.0";
});

// ILexwareClient injizieren
```

Mehrere Lexware-Konten (z. B. eines je Mandant Ihres SaaS):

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
            // Bestellung als bezahlt markieren ...
        }
    }
}
```

Den Endpunkt einmalig registrieren (idempotent):

```csharp
await lexware.EventSubscriptions.EnsureAsync(
    new Uri("https://example.org/webhooks/lexware"),
    [EventType.InvoiceStatusChanged, EventType.PaymentChanged]);
```

Lexware wartet höchstens 5 Sekunden auf eine Antwort und wiederholt fehlgeschlagene Zustellungen. Halten Sie den Handler kurz und lagern Sie längere Arbeit in eine Warteschlange aus.

## MCP-Server

Gibt jedem MCP-Client Zugriff auf Fragen wie *„Welche Rechnungen sind überfällig und um wie viel?“* oder *„Bereite eine Rechnung für die Muster GmbH vor: 32 Stunden Entwicklung zu 95 €“*.

```bash
dotnet tool install -g Kontor.Lexware.Mcp --prerelease
```

Client-Konfiguration:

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

| Werkzeug | Zugriff |
|---|---|
| `lexware_profile`, `lexware_search_contacts`, `lexware_get_contact`, `lexware_search_articles` | lesen |
| `lexware_list_vouchers`, `lexware_open_invoices`, `lexware_get_invoice`, `lexware_payment_status` | lesen |
| `lexware_download_document` | speichert PDF/XML in `LEXWARE_DOWNLOAD_DIR` |
| `lexware_create_contact`, `lexware_create_invoice_draft` | schreiben |

Rechnungen werden **nur als Entwurf** angelegt; abgeschlossen werden sie von einem Menschen in Lexware Office, denn erst dabei wird eine rechtlich verbindliche Rechnungsnummer vergeben. Mit `LEXWARE_MCP_READONLY=true` entfallen alle schreibenden Werkzeuge.

## Konfiguration

| Option | Standard | |
|---|---|---|
| `ApiKey` | — | erforderlich |
| `BaseAddress` | `https://api.lexware.io/` | |
| `RequestsPerSecond` | `2` | je API-Schlüssel, von allen Clients geteilt |
| `MaxRetries` | `4` | |
| `RetryBaseDelay` | `1s` | exponentiell mit Zufallsanteil, `Retry-After` hat Vorrang |
| `Timeout` | `35s` | das Gateway bricht nach 30 s ab |

## Bauen

```bash
dotnet build
dotnet test
dotnet pack -c Release -o artifacts
```

## Ausblick

- `Kontor.SevDesk` — derselbe Ansatz für sevDesk
- `Kontor.Accounting` — eine gemeinsame Abstraktion über beide, für Software, die wahlweise eines der Buchhaltungssysteme unterstützen muss

## Lizenz

MIT

---

Die englische [README.md](README.md) ist maßgeblich; bei Abweichungen gilt sie.
