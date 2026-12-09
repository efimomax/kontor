using System.ComponentModel;
using System.Globalization;
using Kontor.Lexware.Models;
using Kontor.Lexware.Resources;
using ModelContextProtocol.Server;

namespace Kontor.Lexware.Mcp;

/// <summary>Runtime settings of the MCP server.</summary>
/// <param name="ReadOnly">When true, tools that create data are not offered.</param>
/// <param name="DownloadDirectory">Folder for downloaded documents.</param>
internal sealed record McpSettings(bool ReadOnly, string DownloadDirectory);

/// <summary>Tools that only read data from Lexware Office.</summary>
[McpServerToolType]
internal sealed class LexwareReadTools(ILexwareClient lexware, McpSettings settings)
{
    [McpServerTool(Name = "lexware_profile", Title = "Organization profile", ReadOnly = true, OpenWorld = true)]
    [Description("Returns the company name, default tax type and small-business (Kleinunternehmer) flag of the connected Lexware Office account. Call this first to understand the account.")]
    public async Task<object> GetProfileAsync(CancellationToken cancellationToken)
    {
        var p = await lexware.Settings.GetProfileAsync(cancellationToken);
        return new { p.OrganizationId, p.CompanyName, TaxType = p.TaxType?.Value, p.SmallBusiness, p.DistanceSalesPrinciple };
    }

    [McpServerTool(Name = "lexware_search_contacts", Title = "Search contacts", ReadOnly = true, OpenWorld = true)]
    [Description("Searches customers and vendors. 'name' and 'email' match substrings and need at least 3 characters. Returns at most 'limit' contacts.")]
    public async Task<object> SearchContactsAsync(
        [Description("Part of the company or person name (min. 3 characters)")] string? name = null,
        [Description("Part of an email address (min. 3 characters)")] string? email = null,
        [Description("Exact customer or vendor number")] int? number = null,
        [Description("true = only customers")] bool? customer = null,
        [Description("true = only vendors")] bool? vendor = null,
        [Description("Maximum number of results (1-100)")] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 100);
        var page = await lexware.Contacts.ListAsync(
            new ContactQuery { Name = name, Email = email, Number = number, Customer = customer, Vendor = vendor },
            new PageRequest(0, limit),
            cancellationToken);

        return new
        {
            page.TotalElements,
            Contacts = page.Content.Select(c => new
            {
                c.Id,
                Name = c.DisplayName,
                CustomerNumber = c.Roles.Customer?.Number,
                VendorNumber = c.Roles.Vendor?.Number,
                Email = c.EmailAddresses?.Business?.FirstOrDefault() ?? c.EmailAddresses?.Office?.FirstOrDefault(),
                City = c.Addresses?.Billing?.FirstOrDefault()?.City,
                c.Archived,
            }),
        };
    }

    [McpServerTool(Name = "lexware_get_contact", Title = "Get contact", ReadOnly = true, OpenWorld = true)]
    [Description("Returns all stored data of one contact, including addresses, VAT id and XRechnung buyer reference.")]
    public async Task<Contact> GetContactAsync([Description("Contact id (UUID)")] Guid id, CancellationToken cancellationToken) =>
        await lexware.Contacts.GetAsync(id, cancellationToken);

    [McpServerTool(Name = "lexware_list_vouchers", Title = "List vouchers", ReadOnly = true, OpenWorld = true)]
    [Description("Lists vouchers (invoices, credit notes, quotations, order confirmations, delivery notes, bookkeeping vouchers) with filters. Dates use yyyy-MM-dd.")]
    public async Task<object> ListVouchersAsync(
        [Description("Comma-separated types: invoice, creditnote, quotation, orderconfirmation, deliverynote, downpaymentinvoice, salesinvoice, salescreditnote, purchaseinvoice, purchasecreditnote. Empty = any.")] string? voucherTypes = null,
        [Description("Comma-separated statuses: draft, open, overdue, paid, paidoff, voided, transferred, sepadebit, accepted, rejected, unchecked. 'overdue' cannot be combined. Empty = any.")] string? voucherStatuses = null,
        [Description("Voucher date from, yyyy-MM-dd")] string? dateFrom = null,
        [Description("Voucher date to, yyyy-MM-dd")] string? dateTo = null,
        [Description("Only vouchers of this contact")] Guid? contactId = null,
        [Description("Maximum number of results (1-250)")] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var query = new VoucherListQuery
        {
            ContactId = contactId,
            VoucherDateFrom = ParseDate(dateFrom),
            VoucherDateTo = ParseDate(dateTo),
            Sort = "voucherDate,DESC",
        };
        foreach (var t in Split(voucherTypes))
        {
            query.VoucherTypes.Add(VoucherType.From(t));
        }

        foreach (var s in Split(voucherStatuses))
        {
            query.VoucherStatuses.Add(VoucherStatus.From(s));
        }

        var page = await lexware.VoucherList.ListAsync(query, new PageRequest(0, Math.Clamp(limit, 1, 250)), cancellationToken);
        return new { page.TotalElements, Vouchers = page.Content.Select(Summarize) };
    }

    [McpServerTool(Name = "lexware_open_invoices", Title = "Open and overdue invoices", ReadOnly = true, OpenWorld = true)]
    [Description("Returns open invoices with open amount, due date and whether they are overdue, plus totals. Useful for receivables and dunning questions.")]
    public async Task<object> OpenInvoicesAsync(
        [Description("Maximum number of invoices to return (1-1000)")] int limit = 200,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 1000);
        var today = DateTimeOffset.UtcNow.Date;
        var items = new List<VoucherListItem>();
        await foreach (var item in lexware.VoucherList.EnumerateOpenInvoicesAsync(cancellationToken))
        {
            items.Add(item);
            if (items.Count >= limit)
            {
                break;
            }
        }

        var overdue = items.Where(i => i.DueDate?.Date < today).ToList();
        return new
        {
            Count = items.Count,
            TotalOpen = items.Sum(i => i.OpenAmount ?? 0),
            OverdueCount = overdue.Count,
            TotalOverdue = overdue.Sum(i => i.OpenAmount ?? 0),
            Invoices = items.Select(i => new
            {
                i.Id,
                i.VoucherNumber,
                i.ContactName,
                i.ContactId,
                VoucherDate = i.VoucherDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                DueDate = i.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                DaysOverdue = i.DueDate is { } due && due.Date < today ? (today - due.Date).Days : 0,
                i.TotalAmount,
                i.OpenAmount,
                i.Currency,
            }),
        };
    }

    [McpServerTool(Name = "lexware_get_invoice", Title = "Get invoice", ReadOnly = true, OpenWorld = true)]
    [Description("Returns one invoice with recipient, line items, totals, tax, payment term and status, plus a link that opens it in Lexware Office.")]
    public async Task<object> GetInvoiceAsync([Description("Invoice id (UUID)")] Guid id, CancellationToken cancellationToken)
    {
        var invoice = await lexware.Invoices.GetAsync(id, cancellationToken);
        return new { Invoice = invoice, OpenInLexware = lexware.Invoices.GetViewUrl(id) };
    }

    [McpServerTool(Name = "lexware_payment_status", Title = "Payment status", ReadOnly = true, OpenWorld = true)]
    [Description("Returns open amount, payment status and individual payments of an invoice, credit note or bookkeeping voucher.")]
    public async Task<Payment> GetPaymentAsync([Description("Voucher id (UUID)")] Guid voucherId, CancellationToken cancellationToken) =>
        await lexware.Payments.GetAsync(voucherId, cancellationToken);

    [McpServerTool(Name = "lexware_search_articles", Title = "Search articles", ReadOnly = true, OpenWorld = true)]
    [Description("Lists products and services with prices. Filter by exact article number or type PRODUCT/SERVICE.")]
    public async Task<object> SearchArticlesAsync(
        [Description("Exact article number")] string? articleNumber = null,
        [Description("PRODUCT or SERVICE")] string? type = null,
        [Description("Maximum number of results (1-250)")] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var page = await lexware.Articles.ListAsync(
            new ArticleQuery { ArticleNumber = articleNumber, Type = string.IsNullOrWhiteSpace(type) ? null : ArticleType.From(type.ToUpperInvariant()) },
            new PageRequest(0, Math.Clamp(limit, 1, 250)),
            cancellationToken);
        return new
        {
            page.TotalElements,
            Articles = page.Content.Select(a => new
            {
                a.Id, a.Title, a.ArticleNumber, Type = a.Type.Value, a.UnitName,
                a.Price.NetPrice, a.Price.GrossPrice, a.Price.TaxRate,
            }),
        };
    }

    [McpServerTool(Name = "lexware_download_document", Title = "Download voucher document", ReadOnly = false, Destructive = false, OpenWorld = true)]
    [Description("Saves the PDF (or the XRechnung/ZUGFeRD XML) of a finalized invoice, credit note, quotation, order confirmation or delivery note to the local download folder and returns the file path. Drafts have no document.")]
    public async Task<object> DownloadDocumentAsync(
        [Description("Voucher id (UUID)")] Guid id,
        [Description("invoice, creditnote, quotation, orderconfirmation or deliverynote")] string voucherType,
        [Description("pdf or xml (xml only for e-invoices)")] string format = "pdf",
        CancellationToken cancellationToken = default)
    {
        var accept = string.Equals(format, "xml", StringComparison.OrdinalIgnoreCase) ? "application/xml" : "application/pdf";
        var file = voucherType.ToLowerInvariant() switch
        {
            "invoice" => await lexware.Invoices.DownloadFileAsync(id, accept, cancellationToken),
            "creditnote" => await lexware.CreditNotes.DownloadFileAsync(id, accept, cancellationToken),
            "quotation" => await lexware.Quotations.DownloadFileAsync(id, accept, cancellationToken),
            "orderconfirmation" => await lexware.OrderConfirmations.DownloadFileAsync(id, accept, cancellationToken),
            "deliverynote" => await lexware.DeliveryNotes.DownloadFileAsync(id, accept, cancellationToken),
            _ => throw new ArgumentException($"Unsupported voucher type '{voucherType}'.", nameof(voucherType)),
        };

        Directory.CreateDirectory(settings.DownloadDirectory);
        var extension = file.ContentType.Contains("xml", StringComparison.OrdinalIgnoreCase) ? ".xml" : ".pdf";
        var name = SafeFileName(file.FileName) ?? $"{voucherType}-{id}{extension}";
        var path = Path.Combine(settings.DownloadDirectory, name);
        await File.WriteAllBytesAsync(path, file.Content, cancellationToken);
        return new { Path = path, file.ContentType, Bytes = file.Content.Length };
    }

    private static object Summarize(VoucherListItem v) => new
    {
        v.Id,
        Type = v.VoucherType.Value,
        Status = v.VoucherStatus.Value,
        v.VoucherNumber,
        VoucherDate = v.VoucherDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DueDate = v.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        v.ContactName,
        v.ContactId,
        v.TotalAmount,
        v.OpenAmount,
        v.Currency,
    };

    internal static DateOnly? ParseDate(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : DateOnly.ParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static IEnumerable<string> Split(string? csv) =>
        string.IsNullOrWhiteSpace(csv)
            ? []
            : csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(s => !string.Equals(s, "any", StringComparison.OrdinalIgnoreCase))
                .Select(s => s.ToLowerInvariant());

    private static string? SafeFileName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var fileName = Path.GetFileName(name);
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(c, '_');
        }

        return fileName.Length == 0 ? null : fileName;
    }
}
