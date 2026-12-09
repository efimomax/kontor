using Kontor.Lexware.Http;
using Kontor.Lexware.Models;

namespace Kontor.Lexware.Resources;

/// <summary>Options for creating a sales voucher.</summary>
public sealed class CreateOptions
{
    /// <summary>Create an open (finalized) voucher instead of a draft. Cannot be undone via API.</summary>
    public bool Finalize { get; set; }

    /// <summary>Pursue an existing sales voucher (e.g. quotation → order confirmation → invoice).</summary>
    public Guid? PrecedingSalesVoucherId { get; set; }

    /// <summary>Draft voucher.</summary>
    public static CreateOptions Draft => new();

    /// <summary>Finalized voucher.</summary>
    public static CreateOptions Finalized => new() { Finalize = true };
}

/// <summary>Common operations of sales voucher endpoints.</summary>
/// <typeparam name="T">Voucher model.</typeparam>
public abstract class SalesVoucherResource<T>
    where T : SalesVoucher
{
    private readonly string _path;
    private readonly string _permalinkSegment;

    private protected SalesVoucherResource(LexwareConnection connection, string path, string permalinkSegment)
    {
        Connection = connection;
        _path = path;
        _permalinkSegment = permalinkSegment;
    }

    private protected LexwareConnection Connection { get; }

    /// <summary>Gets a voucher by id.</summary>
    public Task<T> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Connection.GetAsync<T>($"{_path}/{id}", cancellationToken);

    /// <summary>
    /// Downloads the rendered document (PDF, or XML for XRechnung invoices).
    /// Drafts have no document; Lexware answers with HTTP 409.
    /// </summary>
    /// <param name="id">Voucher id.</param>
    /// <param name="accept">
    /// <c>application/pdf</c>, <c>application/xml</c> or <c>*/*</c>. For XRechnung invoices the
    /// XML is the legally valid e-invoice; the PDF is only a visualization.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public Task<LexwareFile> DownloadFileAsync(Guid id, string accept = "application/pdf", CancellationToken cancellationToken = default) =>
        Connection.DownloadAsync($"{_path}/{id}/file", accept, cancellationToken);

    /// <summary>Web app link that opens the voucher.</summary>
    public Uri GetViewUrl(Guid id) => new(Connection.AppAddress, $"permalink/{_permalinkSegment}/view/{id}");

    /// <summary>Web app link that opens the voucher in edit mode (drafts only).</summary>
    public Uri GetEditUrl(Guid id) => new(Connection.AppAddress, $"permalink/{_permalinkSegment}/edit/{id}");

    private protected Task<ResourceReference> CreateCoreAsync(T voucher, CreateOptions? options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(voucher);
        if (voucher.LineItems.Count > 300)
        {
            throw new ArgumentException("A voucher can have at most 300 line items.", nameof(voucher));
        }

        var q = new Query()
            .Add("finalize", options?.Finalize == true ? true : null)
            .Add("precedingSalesVoucherId", options?.PrecedingSalesVoucherId);
        return Connection.PostAsync<ResourceReference>(_path + q, voucher, cancellationToken);
    }
}

/// <summary>Invoices.</summary>
public sealed class InvoicesResource : SalesVoucherResource<Invoice>
{
    internal InvoicesResource(LexwareConnection connection)
        : base(connection, "v1/invoices", "invoices")
    {
    }

    /// <summary>Creates an invoice, as draft unless <see cref="CreateOptions.Finalize"/> is set.</summary>
    public Task<ResourceReference> CreateAsync(Invoice invoice, CreateOptions? options = null, CancellationToken cancellationToken = default) =>
        CreateCoreAsync(invoice, options, cancellationToken);

    /// <summary>Downloads the XRechnung / ZUGFeRD XML of a finalized e-invoice.</summary>
    public Task<LexwareFile> DownloadXmlAsync(Guid id, CancellationToken cancellationToken = default) =>
        DownloadFileAsync(id, "application/xml", cancellationToken);
}

/// <summary>Credit notes.</summary>
public sealed class CreditNotesResource : SalesVoucherResource<CreditNote>
{
    internal CreditNotesResource(LexwareConnection connection)
        : base(connection, "v1/credit-notes", "credit-notes")
    {
    }

    /// <summary>Creates a credit note, optionally for an existing invoice.</summary>
    public Task<ResourceReference> CreateAsync(CreditNote creditNote, CreateOptions? options = null, CancellationToken cancellationToken = default) =>
        CreateCoreAsync(creditNote, options, cancellationToken);
}

/// <summary>Quotations.</summary>
public sealed class QuotationsResource : SalesVoucherResource<Quotation>
{
    internal QuotationsResource(LexwareConnection connection)
        : base(connection, "v1/quotations", "quotations")
    {
    }

    /// <summary>Creates a quotation.</summary>
    public Task<ResourceReference> CreateAsync(Quotation quotation, CreateOptions? options = null, CancellationToken cancellationToken = default) =>
        CreateCoreAsync(quotation, options, cancellationToken);
}

/// <summary>Order confirmations.</summary>
public sealed class OrderConfirmationsResource : SalesVoucherResource<OrderConfirmation>
{
    internal OrderConfirmationsResource(LexwareConnection connection)
        : base(connection, "v1/order-confirmations", "order-confirmations")
    {
    }

    /// <summary>Creates an order confirmation, optionally from a quotation.</summary>
    public Task<ResourceReference> CreateAsync(OrderConfirmation orderConfirmation, CreateOptions? options = null, CancellationToken cancellationToken = default) =>
        CreateCoreAsync(orderConfirmation, options, cancellationToken);
}

/// <summary>Delivery notes.</summary>
public sealed class DeliveryNotesResource : SalesVoucherResource<DeliveryNote>
{
    internal DeliveryNotesResource(LexwareConnection connection)
        : base(connection, "v1/delivery-notes", "delivery-notes")
    {
    }

    /// <summary>Creates a delivery note.</summary>
    public Task<ResourceReference> CreateAsync(DeliveryNote deliveryNote, CreateOptions? options = null, CancellationToken cancellationToken = default) =>
        CreateCoreAsync(deliveryNote, options, cancellationToken);
}

/// <summary>Dunnings.</summary>
public sealed class DunningsResource : SalesVoucherResource<Dunning>
{
    internal DunningsResource(LexwareConnection connection)
        : base(connection, "v1/dunnings", "dunnings")
    {
    }

    /// <summary>Creates a dunning (always a draft) for an existing invoice.</summary>
    public Task<ResourceReference> CreateAsync(Guid invoiceId, Dunning dunning, CancellationToken cancellationToken = default) =>
        CreateCoreAsync(dunning, new CreateOptions { PrecedingSalesVoucherId = invoiceId }, cancellationToken);
}

/// <summary>Down payment invoices (read-only).</summary>
public sealed class DownPaymentInvoicesResource : SalesVoucherResource<DownPaymentInvoice>
{
    internal DownPaymentInvoicesResource(LexwareConnection connection)
        : base(connection, "v1/down-payment-invoices", "down-payment-invoices")
    {
    }
}
