using System.Net;
using Kontor.Lexware.Models;
using Kontor.Lexware.Resources;

namespace Kontor.Lexware.Tests;

public class ClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Sends_bearer_token_and_relative_path()
    {
        var handler = new FakeHandler().Respond(HttpStatusCode.OK, """{ "organizationId": "aa93e8a8-2aa3-470b-b914-caad8a255dd8", "companyName": "Kontor GmbH", "smallBusiness": false, "taxType": "net" }""");
        using var client = TestClient.Create(handler);

        var profile = await client.Settings.GetProfileAsync(Ct);

        Assert.Equal("Kontor GmbH", profile.CompanyName);
        Assert.Equal(TaxType.Net, profile.TaxType);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("https://api.lexware.io/v1/profile", request.Uri.ToString());
        Assert.StartsWith("Bearer test-key-", request.Authorization, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_invoice_passes_finalize_and_preceding_voucher()
    {
        var quotationId = Guid.NewGuid();
        var handler = new FakeHandler().Respond(HttpStatusCode.Created, $$"""{ "id": "{{Guid.NewGuid()}}", "version": 1 }""");
        using var client = TestClient.Create(handler);

        var invoice = new Invoice { Address = VoucherAddress.ForContact(Guid.NewGuid()) };
        invoice.LineItems.Add(LineItem.CustomNet("Wartung", 1, "Pauschale", 250, 19));
        var created = await client.Invoices.CreateAsync(invoice, new CreateOptions { Finalize = true, PrecedingSalesVoucherId = quotationId }, Ct);

        Assert.Equal(1, created.Version);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"/v1/invoices?finalize=true&precedingSalesVoucherId={quotationId}", request.PathAndQuery);
        Assert.Contains("\"name\":\"Wartung\"", request.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Draft_invoice_has_no_query_string()
    {
        var handler = new FakeHandler().Respond(HttpStatusCode.Created, $$"""{ "id": "{{Guid.NewGuid()}}", "version": 1 }""");
        using var client = TestClient.Create(handler);

        await client.Invoices.CreateAsync(new Invoice(), cancellationToken: Ct);

        Assert.Equal("/v1/invoices", handler.Requests[0].PathAndQuery);
    }

    [Fact]
    public async Task Too_many_line_items_are_rejected_locally()
    {
        using var client = TestClient.Create(new FakeHandler());
        var invoice = new Invoice();
        for (var i = 0; i < 301; i++)
        {
            invoice.LineItems.Add(LineItem.TextLine($"Zeile {i}"));
        }

        await Assert.ThrowsAsync<ArgumentException>(() => client.Invoices.CreateAsync(invoice, cancellationToken: Ct));
    }

    [Fact]
    public async Task Voucher_list_builds_filter_query()
    {
        var contactId = Guid.NewGuid();
        var handler = new FakeHandler().Respond(HttpStatusCode.OK, """{ "content": [], "first": true, "last": true, "totalPages": 0, "totalElements": 0 }""");
        using var client = TestClient.Create(handler);

        var query = new VoucherListQuery
        {
            ContactId = contactId,
            VoucherDateFrom = new DateOnly(2026, 1, 1),
            VoucherDateTo = new DateOnly(2026, 12, 31),
            Sort = "voucherDate,DESC",
        };
        query.VoucherTypes.Add(VoucherType.Invoice);
        query.VoucherTypes.Add(VoucherType.CreditNote);
        query.VoucherStatuses.Add(VoucherStatus.Open);

        await client.VoucherList.ListAsync(query, new PageRequest(2, 100), Ct);

        Assert.Equal(
            $"/v1/voucherlist?voucherType=invoice%2Ccreditnote&voucherStatus=open&contactId={contactId}&voucherDateFrom=2026-01-01&voucherDateTo=2026-12-31&sort=voucherDate%2CDESC&page=2&size=100",
            handler.Requests[0].PathAndQuery);
    }

    [Fact]
    public async Task Voucher_list_defaults_to_any()
    {
        var handler = new FakeHandler().Respond(HttpStatusCode.OK, """{ "content": [], "last": true }""");
        using var client = TestClient.Create(handler);

        await client.VoucherList.ListAsync(cancellationToken: Ct);

        Assert.Equal("/v1/voucherlist?voucherType=any&voucherStatus=any&page=0&size=25", handler.Requests[0].PathAndQuery);
    }

    [Fact]
    public async Task Overdue_cannot_be_combined()
    {
        using var client = TestClient.Create(new FakeHandler());
        var query = new VoucherListQuery();
        query.VoucherStatuses.Add(VoucherStatus.Overdue);
        query.VoucherStatuses.Add(VoucherStatus.Open);

        await Assert.ThrowsAsync<ArgumentException>(() => client.VoucherList.ListAsync(query, cancellationToken: Ct));
    }

    [Fact]
    public async Task Page_size_is_validated()
    {
        using var client = TestClient.Create(new FakeHandler());
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Contacts.ListAsync(page: new PageRequest(0, 500), cancellationToken: Ct));
    }

    [Fact]
    public async Task Enumerate_walks_all_pages()
    {
        static string Page(int number, bool last, params string[] names) =>
            $$"""{ "content": [{{string.Join(",", names.Select(n => $$"""{ "id": "{{Guid.NewGuid()}}", "roles": { "customer": {} }, "company": { "name": "{{n}}" } }"""))}}], "number": {{number}}, "totalPages": 3, "last": {{(last ? "true" : "false")}} }""";

        var handler = new FakeHandler()
            .Respond(HttpStatusCode.OK, Page(0, false, "A", "B"))
            .Respond(HttpStatusCode.OK, Page(1, false, "C"))
            .Respond(HttpStatusCode.OK, Page(2, true, "D"));
        using var client = TestClient.Create(handler);

        var names = new List<string>();
        await foreach (var contact in client.Contacts.EnumerateAsync(cancellationToken: Ct))
        {
            names.Add(contact.DisplayName);
        }

        Assert.Equal(["A", "B", "C", "D"], names);
        Assert.Equal(3, handler.Requests.Count);
        Assert.EndsWith("page=2&size=250", handler.Requests[2].PathAndQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Download_returns_bytes_and_content_type()
    {
        var handler = new FakeHandler().Respond(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent("%PDF-1.7"u8.ToArray()) };
            response.Content.Headers.ContentType = new("application/pdf");
            response.Content.Headers.ContentDisposition = new("attachment") { FileName = "\"RE0042.pdf\"" };
            return response;
        });
        using var client = TestClient.Create(handler);
        var id = Guid.NewGuid();

        var file = await client.Invoices.DownloadFileAsync(id, cancellationToken: Ct);

        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal("RE0042.pdf", file.FileName);
        Assert.Equal($"/v1/invoices/{id}/file", handler.Requests[0].PathAndQuery);
        Assert.Equal("application/pdf", handler.Requests[0].Accept);
    }

    [Fact]
    public async Task Upload_sends_multipart_with_type_voucher()
    {
        var handler = new FakeHandler().Respond(HttpStatusCode.Accepted, $$"""{ "id": "{{Guid.NewGuid()}}", "voucherId": "{{Guid.NewGuid()}}" }""");
        using var client = TestClient.Create(handler);
        using var stream = new MemoryStream("<Invoice/>"u8.ToArray());

        var result = await client.Files.UploadVoucherAsync(stream, "rechnung.xml", cancellationToken: Ct);

        Assert.NotNull(result.VoucherId);
        var body = handler.Requests[0].Body!;
        Assert.Contains("name=file; filename=rechnung.xml", body, StringComparison.Ordinal);
        Assert.Contains("name=type", body, StringComparison.Ordinal);
        Assert.Contains("voucher", body, StringComparison.Ordinal);
        Assert.Contains("application/xml", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Event_subscription_requires_https()
    {
        using var client = TestClient.Create(new FakeHandler());
        await Assert.ThrowsAsync<ArgumentException>(() =>
            client.EventSubscriptions.CreateAsync(EventType.InvoiceStatusChanged, new Uri("http://example.org/hook"), Ct));
    }

    [Fact]
    public async Task Ensure_subscriptions_creates_only_missing_ones()
    {
        var callback = new Uri("https://example.org/webhooks/lexware");
        var handler = new FakeHandler()
            .Respond(HttpStatusCode.OK, $$"""{ "content": [ { "subscriptionId": "{{Guid.NewGuid()}}", "eventType": "invoice.created", "callbackUrl": "{{callback}}" } ] }""")
            .Respond(HttpStatusCode.Created, $$"""{ "subscriptionId": "{{Guid.NewGuid()}}", "eventType": "payment.changed", "callbackUrl": "{{callback}}" }""");
        using var client = TestClient.Create(handler);

        var result = await client.EventSubscriptions.EnsureAsync(callback, [EventType.InvoiceCreated, EventType.PaymentChanged], Ct);

        Assert.Equal(2, result.Count);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(HttpMethod.Post, handler.Requests[1].Method);
        Assert.Contains("\"eventType\":\"payment.changed\"", handler.Requests[1].Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Modify_reloads_and_retries_on_version_conflict()
    {
        var id = Guid.NewGuid();
        string ContactJson(int version) => $$"""{ "id": "{{id}}", "version": {{version}}, "roles": { "customer": { "number": 1 } }, "company": { "name": "Alt" } }""";

        var handler = new FakeHandler()
            .Respond(HttpStatusCode.OK, ContactJson(1))
            .Respond(HttpStatusCode.Conflict, """{ "IssueList": [ { "i18nKey": "optimistic_locking_failure", "source": "version", "type": "validation_failure" } ] }""")
            .Respond(HttpStatusCode.OK, ContactJson(2))
            .Respond(HttpStatusCode.OK, $$"""{ "id": "{{id}}", "version": 3 }""");
        using var client = TestClient.Create(handler);

        var result = await client.Contacts.ModifyAsync(id, c => c.Company!.Name = "Neu", cancellationToken: Ct);

        Assert.Equal(3, result.Version);
        Assert.Equal(4, handler.Requests.Count);
        Assert.Contains("\"version\":2", handler.Requests[3].Body, StringComparison.Ordinal);
        Assert.Contains("\"name\":\"Neu\"", handler.Requests[3].Body, StringComparison.Ordinal);
    }

    [Fact]
    public void Deeplinks_point_to_web_app()
    {
        using var client = TestClient.Create(new FakeHandler());
        var id = Guid.Parse("e9066f04-8cc7-4616-93f8-ac9ecc8479c8");

        Assert.Equal($"https://app.lexware.de/permalink/invoices/edit/{id}", client.Invoices.GetEditUrl(id).ToString());
        Assert.Equal($"https://app.lexware.de/permalink/contacts/view/{id}", client.Contacts.GetViewUrl(id).ToString());
    }
}
