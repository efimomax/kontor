# Kontor.Lexware

[English](README.md) · [Deutsch](README.de.md) · **Русский**

Типизированный .NET-клиент для **Lexware Office Public API** (бывший lexoffice) с endpoint'ом ASP.NET Core для вебхуков и MCP-сервером.

[![CI](https://github.com/efimomax/kontor/actions/workflows/ci.yml/badge.svg)](https://github.com/efimomax/kontor/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Kontor.Lexware.svg)](https://www.nuget.org/packages/Kontor.Lexware)

| Пакет | Назначение |
|---|---|
| `Kontor.Lexware` | Клиент API: контакты, артикулы, счета, кредит-ноты, предложения, подтверждения заказов, накладные, напоминания об оплате, авансовые счета, учётные документы, общий список документов, файлы, платежи, подписки на события, шаблоны регулярных счетов, профиль и справочники |
| `Kontor.Lexware.AspNetCore` | Minimal API endpoint для вебхуков с проверкой подписи RSA-SHA512 |
| `Kontor.Lexware.Mcp` | Локальный MCP-сервер (stdio): дебиторка, контакты, платежи и черновики счетов для любого MCP-клиента |

Поддерживаются .NET 8 и .NET 10. Используется актуальный шлюз `https://api.lexware.io`.

> Неофициальный проект. Не связан с Haufe-Lexware GmbH & Co. KG, не одобрен и не поддерживается ею. «Lexware» — товарный знак своего владельца.

## Как это работает

![Как работает Kontor.Lexware: запросы, вебхуки и типовые сценарии](https://raw.githubusercontent.com/efimomax/kontor/main/docs/architecture.ru.png)

## Зачем

- **Встроенное ограничение частоты.** Lexware разрешает 2 запроса в секунду на API-ключ и всё сверх этого отклоняет с HTTP 429. Kontor распределяет запросы через token bucket, общий для всех клиентов с одним ключом, поэтому параллельный код не упирается в лимит.
- **Безопасные повторы.** HTTP 429 и ответ шлюза 500 «rate limit exceeded» повторяются для всех методов (запрос не был выполнен). 502/503/504 — только для GET, PUT и DELETE.
- **Понимает оба формата ошибок.** Старый формат `IssueList` и новый problem-формат приводятся к одной иерархии исключений с ошибками по полям и `traceId` для поддержки Lexware.
- **Перечисления, устойчивые к новым значениям.** Виды налогов, статусы и типы событий хранятся как строки: незнакомое значение от API сохраняется и не ломает десериализацию.
- **Помощь с оптимистичной блокировкой.** `ModifyAsync` при HTTP 409 перечитывает запись и применяет ваше изменение заново.
- **Мультитенантность.** `ILexwareClientFactory` создаёт клиентов по API-ключу каждого вашего клиента поверх `IHttpClientFactory`, у каждого свой лимит.
- **Проверенные вебхуки.** Официальный публичный ключ встроен; подпись проверяется и по исходному телу запроса, и по переформатированному JSON.

## Установка

```bash
dotnet add package Kontor.Lexware --prerelease
dotnet add package Kontor.Lexware.AspNetCore --prerelease   # webhooks
```

API-ключ создаётся в Lexware Office в разделе *Erweiterungen → Public API* (доступно с версии XL).

## Быстрый старт

```csharp
using Kontor.Lexware;
using Kontor.Lexware.Models;
using Kontor.Lexware.Resources;

using var lexware = new LexwareClient(Environment.GetEnvironmentVariable("LEXWARE_API_KEY")!);

var profile = await lexware.Settings.GetProfileAsync();

// Создать клиента
var customer = Contact.CompanyCustomer("Muster GmbH");
customer.Addresses = new() { Billing = [new() { Street = "Hauptstraße 1", Zip = "57299", City = "Burbach", CountryCode = "DE" }] };
var created = await lexware.Contacts.CreateAsync(customer);

// Создать черновик счёта
var invoice = new Invoice
{
    VoucherDate = DateTimeOffset.Now,
    Address = VoucherAddress.ForContact(created.Id),
    TaxConditions = new() { TaxType = TaxType.Net },
    ShippingConditions = ShippingConditions.ServiceBetween(new(2026, 11, 1, 0, 0, 0, TimeSpan.FromHours(1)), new(2026, 11, 30, 0, 0, 0, TimeSpan.FromHours(1))),
    PaymentConditions = PaymentConditions.DueIn(14),
};
invoice.LineItems.Add(LineItem.CustomNet("Softwareentwicklung", 32, "Stunde", 95m, 19));

var draft = await lexware.Invoices.CreateAsync(invoice);                 // черновик
// var open = await lexware.Invoices.CreateAsync(invoice, CreateOptions.Finalized);

Console.WriteLine(lexware.Invoices.GetEditUrl(draft.Id));               // открыть в веб-приложении
```

### Дебиторская задолженность

```csharp
await foreach (var item in lexware.VoucherList.EnumerateOpenInvoicesAsync())
{
    Console.WriteLine($"{item.VoucherNumber} {item.ContactName} {item.OpenAmount:N2} срок {item.DueDate:d}");
}
```

### Фильтр списка документов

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

var xml = await lexware.Invoices.DownloadXmlAsync(id);   // юридически значимый электронный счёт
```

### Входящие счета

```csharp
await using var pdf = File.OpenRead("eingangsrechnung.pdf");
var upload = await lexware.Files.UploadVoucherAsync(pdf, "eingangsrechnung.pdf");
// Lexware создаёт документ в статусе «Zu prüfen» (требует проверки): upload.VoucherId
```

### Одновременные изменения

```csharp
await lexware.Contacts.ModifyAsync(contactId, c => c.Note = "Zahlt immer pünktlich");
```

### Ошибки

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
catch (LexwareConflictException) { /* устаревшая версия или черновик без документа */ }
catch (LexwareApiException ex) { Console.WriteLine($"{ex.StatusCode} trace {ex.TraceId}"); }
```

## Внедрение зависимостей

```csharp
builder.Services.AddLexwareClient(o =>
{
    o.ApiKey = builder.Configuration["Lexware:ApiKey"]!;
    o.UserAgent = "MyApp/1.0";
});

// внедряйте ILexwareClient
```

Несколько аккаунтов Lexware (например, по одному на каждого клиента вашего SaaS):

```csharp
builder.Services.AddLexwareClientFactory();

app.MapGet("/tenants/{id}/receivables", async (string id, ILexwareClientFactory factory, ITenantStore tenants) =>
{
    var lexware = factory.Create(await tenants.GetLexwareKeyAsync(id));
    return await lexware.VoucherList.ListAsync();
});
```

## Вебхуки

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
            // отметить заказ как оплаченный ...
        }
    }
}
```

Зарегистрировать endpoint один раз (идемпотентно):

```csharp
await lexware.EventSubscriptions.EnsureAsync(
    new Uri("https://example.org/webhooks/lexware"),
    [EventType.InvoiceStatusChanged, EventType.PaymentChanged]);
```

Lexware ждёт ответа не больше 5 секунд и повторяет неудачные доставки, поэтому обработчик должен быть коротким, а долгую работу лучше отправлять в очередь.

## MCP-сервер

Даёт любому MCP-клиенту ответы на вопросы вроде *«Какие счета просрочены и на сколько?»* или *«Подготовь счёт для Muster GmbH: 32 часа разработки по 95 €»*.

```bash
dotnet tool install -g Kontor.Lexware.Mcp --prerelease
```

Настройка клиента:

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

| Инструмент | Доступ |
|---|---|
| `lexware_profile`, `lexware_search_contacts`, `lexware_get_contact`, `lexware_search_articles` | чтение |
| `lexware_list_vouchers`, `lexware_open_invoices`, `lexware_get_invoice`, `lexware_payment_status` | чтение |
| `lexware_download_document` | сохраняет PDF/XML в `LEXWARE_DOWNLOAD_DIR` |
| `lexware_create_contact`, `lexware_create_invoice_draft` | запись |

Счета создаются **только черновиками**; финализирует их человек в Lexware Office, потому что при этом присваивается юридически значимый номер счёта. `LEXWARE_MCP_READONLY=true` полностью убирает инструменты записи.

## Настройки

| Параметр | По умолчанию | |
|---|---|---|
| `ApiKey` | — | обязателен |
| `BaseAddress` | `https://api.lexware.io/` | |
| `RequestsPerSecond` | `2` | на API-ключ, общий для всех клиентов |
| `MaxRetries` | `4` | |
| `RetryBaseDelay` | `1s` | экспоненциально со случайной добавкой, `Retry-After` в приоритете |
| `Timeout` | `35s` | шлюз обрывает запрос через 30 с |

## Сборка

```bash
dotnet build
dotnet test
dotnet pack -c Release -o artifacts
```

## Планы

- `Kontor.SevDesk` — тот же подход для sevDesk
- `Kontor.Accounting` — общая абстракция над обоими, для программ, которые должны поддерживать любую из двух бухгалтерий

## Лицензия

MIT

---

Основной документ — английский [README.md](README.md); при расхождениях действует он.
