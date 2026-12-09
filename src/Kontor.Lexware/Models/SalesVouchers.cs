using System.Text.Json.Serialization;

namespace Kontor.Lexware.Models;

/// <summary>
/// Fields shared by vouchers written in Lexware Office: invoices, credit notes,
/// quotations, order confirmations, delivery notes, dunnings and down payment invoices.
/// </summary>
public abstract class SalesVoucher : VersionedResource
{
    /// <summary>Creation time. Read-only.</summary>
    public DateTimeOffset? CreatedDate { get; set; }
    /// <summary>Last change. Read-only.</summary>
    public DateTimeOffset? UpdatedDate { get; set; }
    /// <summary>Voucher language, <c>de</c> or <c>en</c>.</summary>
    public string? Language { get; set; }
    /// <summary>True if archived. Read-only.</summary>
    public bool Archived { get; set; }
    /// <summary>Status. Read-only; use <c>finalize=true</c> on create to get an open voucher.</summary>
    public VoucherStatus? VoucherStatus { get; set; }
    /// <summary>Voucher number. Assigned when the voucher is finalized. Read-only.</summary>
    public string? VoucherNumber { get; set; }
    /// <summary>Voucher date.</summary>
    public DateTimeOffset VoucherDate { get; set; }
    /// <summary>Recipient: reference an existing contact or give a one-off address.</summary>
    public VoucherAddress Address { get; set; } = new();
    /// <summary>Line items, max. 300.</summary>
    public List<LineItem> LineItems { get; set; } = [];
    /// <summary>Totals. On create only <c>currency</c> is required.</summary>
    public TotalPrice TotalPrice { get; set; } = new();
    /// <summary>Tax amounts per rate. Read-only.</summary>
    public List<TaxAmount>? TaxAmounts { get; set; }
    /// <summary>Tax treatment.</summary>
    public TaxConditions TaxConditions { get; set; } = new();
    /// <summary>Document title, e.g. "Rechnung".</summary>
    public string? Title { get; set; }
    /// <summary>Text above the line items.</summary>
    public string? Introduction { get; set; }
    /// <summary>Text below the line items.</summary>
    public string? Remark { get; set; }
    /// <summary>Generated document reference. Read-only.</summary>
    public VoucherFiles? Files { get; set; }
}

/// <summary>Invoice (<c>/v1/invoices</c>).</summary>
public sealed class Invoice : SalesVoucher
{
    /// <summary>Due date. Read-only, derived from payment conditions.</summary>
    public DateTimeOffset? DueDate { get; set; }
    /// <summary>Payment term.</summary>
    public PaymentConditions? PaymentConditions { get; set; }
    /// <summary>Delivery or service date. Required.</summary>
    public ShippingConditions ShippingConditions { get; set; } = new();
    /// <summary>
    /// XRechnung data. When set, <c>buyerReference</c> (Leitweg-ID) is required; an empty
    /// string creates a standard invoice for a contact that is configured for XRechnung.
    /// </summary>
    public InvoiceXRechnung? XRechnung { get; set; }
    /// <summary>Electronic invoice profile of the generated document. Read-only.</summary>
    public ElectronicDocumentProfile? ElectronicDocumentProfile { get; set; }
    /// <summary>True for a closing invoice (Schlussrechnung). Read-only.</summary>
    public bool? ClosingInvoice { get; set; }
    /// <summary>Related vouchers (quotation, order confirmation, …). Read-only.</summary>
    public List<RelatedVoucher>? RelatedVouchers { get; set; }
}

/// <summary>Credit note (<c>/v1/credit-notes</c>).</summary>
public sealed class CreditNote : SalesVoucher
{
    /// <summary>Related vouchers. Read-only.</summary>
    public List<RelatedVoucher>? RelatedVouchers { get; set; }
}

/// <summary>Quotation (<c>/v1/quotations</c>).</summary>
public sealed class Quotation : SalesVoucher
{
    /// <summary>Date until which the quotation is valid.</summary>
    public DateTimeOffset? ExpirationDate { get; set; }
    /// <summary>Payment term.</summary>
    public PaymentConditions? PaymentConditions { get; set; }
    /// <summary>Delivery or service date.</summary>
    public ShippingConditions? ShippingConditions { get; set; }
    /// <summary>Related vouchers. Read-only.</summary>
    public List<RelatedVoucher>? RelatedVouchers { get; set; }
}

/// <summary>Order confirmation (<c>/v1/order-confirmations</c>).</summary>
public sealed class OrderConfirmation : SalesVoucher
{
    /// <summary>Payment term.</summary>
    public PaymentConditions? PaymentConditions { get; set; }
    /// <summary>Delivery or service date. Required.</summary>
    public ShippingConditions ShippingConditions { get; set; } = new();
    /// <summary>Free text with delivery terms.</summary>
    public string? DeliveryTerms { get; set; }
    /// <summary>Related vouchers. Read-only.</summary>
    public List<RelatedVoucher>? RelatedVouchers { get; set; }
}

/// <summary>Delivery note (<c>/v1/delivery-notes</c>).</summary>
public sealed class DeliveryNote : SalesVoucher
{
    /// <summary>Delivery date. Required.</summary>
    public ShippingConditions ShippingConditions { get; set; } = new();
    /// <summary>Delivery terms.</summary>
    public string? DeliveryTerms { get; set; }
    /// <summary>Related vouchers. Read-only.</summary>
    public List<RelatedVoucher>? RelatedVouchers { get; set; }
}

/// <summary>Dunning (<c>/v1/dunnings</c>). Always created as draft for an existing invoice.</summary>
public sealed class Dunning : SalesVoucher
{
    /// <summary>Delivery or service date. Required.</summary>
    public ShippingConditions ShippingConditions { get; set; } = new();
    /// <summary>Related vouchers. Read-only.</summary>
    public List<RelatedVoucher>? RelatedVouchers { get; set; }
}

/// <summary>Down payment invoice (<c>/v1/down-payment-invoices</c>). Read-only.</summary>
public sealed class DownPaymentInvoice : SalesVoucher
{
    /// <summary>Due date.</summary>
    public DateTimeOffset? DueDate { get; set; }
    /// <summary>Payment term.</summary>
    public PaymentConditions? PaymentConditions { get; set; }
    /// <summary>Delivery or service date.</summary>
    public ShippingConditions? ShippingConditions { get; set; }
    /// <summary>Closing invoice that references this down payment invoice.</summary>
    public Guid? ClosingInvoiceId { get; set; }
}

/// <summary>Recipient of a sales voucher.</summary>
public sealed class VoucherAddress
{
    /// <summary>Id of an existing contact. When set, the other fields are taken from the contact.</summary>
    public Guid? ContactId { get; set; }
    /// <summary>Recipient name (one-off address).</summary>
    public string? Name { get; set; }
    /// <summary>Address supplement.</summary>
    public string? Supplement { get; set; }
    /// <summary>Street and house number.</summary>
    public string? Street { get; set; }
    /// <summary>City.</summary>
    public string? City { get; set; }
    /// <summary>Postal code.</summary>
    public string? Zip { get; set; }
    /// <summary>ISO 3166 alpha-2 country code. Required for one-off addresses.</summary>
    public string? CountryCode { get; set; }
    /// <summary>Contact person printed on the voucher.</summary>
    public string? ContactPerson { get; set; }

    /// <summary>Address that references an existing contact.</summary>
    public static VoucherAddress ForContact(Guid contactId) => new() { ContactId = contactId };
}

/// <summary>Line item of a sales voucher.</summary>
public sealed class LineItem
{
    /// <summary>Article id for <see cref="LineItemType.Service"/> and <see cref="LineItemType.Material"/>.</summary>
    public Guid? Id { get; set; }
    /// <summary>Line item type.</summary>
    public LineItemType Type { get; set; } = LineItemType.Custom;
    /// <summary>Name.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>Description.</summary>
    public string? Description { get; set; }
    /// <summary>Quantity. Not used for text items.</summary>
    public decimal? Quantity { get; set; }
    /// <summary>Unit, e.g. "Stunde".</summary>
    public string? UnitName { get; set; }
    /// <summary>Unit price. Not used for text items.</summary>
    public UnitPrice? UnitPrice { get; set; }
    /// <summary>Discount in percent.</summary>
    public decimal? DiscountPercentage { get; set; }
    /// <summary>Line total. Read-only.</summary>
    public decimal? LineItemAmount { get; set; }

    /// <summary>Free line item with a net price.</summary>
    public static LineItem CustomNet(string name, decimal quantity, string unitName, decimal netAmount, decimal taxRatePercentage, string? description = null) => new()
    {
        Type = LineItemType.Custom,
        Name = name,
        Description = description,
        Quantity = quantity,
        UnitName = unitName,
        UnitPrice = new UnitPrice { NetAmount = netAmount, TaxRatePercentage = taxRatePercentage },
    };

    /// <summary>Free line item with a gross price.</summary>
    public static LineItem CustomGross(string name, decimal quantity, string unitName, decimal grossAmount, decimal taxRatePercentage, string? description = null) => new()
    {
        Type = LineItemType.Custom,
        Name = name,
        Description = description,
        Quantity = quantity,
        UnitName = unitName,
        UnitPrice = new UnitPrice { GrossAmount = grossAmount, TaxRatePercentage = taxRatePercentage },
    };

    /// <summary>Text-only line.</summary>
    public static LineItem TextLine(string name, string? description = null) => new()
    {
        Type = LineItemType.Text,
        Name = name,
        Description = description,
    };
}

/// <summary>Totals of a voucher.</summary>
public sealed class TotalPrice
{
    /// <summary>Currency, currently <c>EUR</c>.</summary>
    public string Currency { get; set; } = "EUR";
    /// <summary>Net total. Read-only.</summary>
    public decimal? TotalNetAmount { get; set; }
    /// <summary>Gross total. Read-only.</summary>
    public decimal? TotalGrossAmount { get; set; }
    /// <summary>Tax total. Read-only.</summary>
    public decimal? TotalTaxAmount { get; set; }
    /// <summary>Absolute discount on the total.</summary>
    public decimal? TotalDiscountAbsolute { get; set; }
    /// <summary>Percentage discount on the total.</summary>
    public decimal? TotalDiscountPercentage { get; set; }
}

/// <summary>Tax amount for one tax rate.</summary>
public sealed class TaxAmount
{
    /// <summary>Tax rate in percent.</summary>
    public decimal TaxRatePercentage { get; set; }
    /// <summary>Tax.</summary>
    [JsonPropertyName("taxAmount")]
    public decimal Amount { get; set; }
    /// <summary>Net amount the tax applies to.</summary>
    public decimal NetAmount { get; set; }
}

/// <summary>Tax treatment of a voucher.</summary>
public sealed class TaxConditions
{
    /// <summary>Tax type.</summary>
    public TaxType TaxType { get; set; } = TaxType.Net;
    /// <summary>Note printed on the voucher, e.g. the legal reason for 0 % VAT.</summary>
    public string? TaxTypeNote { get; set; }
}

/// <summary>Payment term.</summary>
public sealed class PaymentConditions
{
    /// <summary>Printed payment term.</summary>
    public string? PaymentTermLabel { get; set; }
    /// <summary>Template with placeholders, as stored in Lexware.</summary>
    public string? PaymentTermLabelTemplate { get; set; }
    /// <summary>Days until the voucher is due.</summary>
    public int? PaymentTermDuration { get; set; }
    /// <summary>Early payment discount (Skonto).</summary>
    public PaymentDiscountConditions? PaymentDiscountConditions { get; set; }

    /// <summary>Simple term: due in <paramref name="days"/> days.</summary>
    public static PaymentConditions DueIn(int days, string? label = null) => new()
    {
        PaymentTermDuration = days,
        PaymentTermLabel = label ?? $"Zahlbar innerhalb von {days} Tagen ohne Abzug.",
    };
}

/// <summary>Early payment discount (Skonto).</summary>
public sealed class PaymentDiscountConditions
{
    /// <summary>Discount in percent.</summary>
    public decimal DiscountPercentage { get; set; }
    /// <summary>Days within which the discount applies.</summary>
    public int DiscountRange { get; set; }
}

/// <summary>Delivery or service date.</summary>
public sealed class ShippingConditions
{
    /// <summary>Date (or start of period).</summary>
    public DateTimeOffset? ShippingDate { get; set; }
    /// <summary>End of period for period types.</summary>
    public DateTimeOffset? ShippingEndDate { get; set; }
    /// <summary>Kind of date.</summary>
    public ShippingType ShippingType { get; set; } = ShippingType.Service;

    /// <summary>Service performed on one date.</summary>
    public static ShippingConditions ServiceOn(DateTimeOffset date) => new() { ShippingType = ShippingType.Service, ShippingDate = date };

    /// <summary>Service performed during a period.</summary>
    public static ShippingConditions ServiceBetween(DateTimeOffset from, DateTimeOffset to) =>
        new() { ShippingType = ShippingType.ServicePeriod, ShippingDate = from, ShippingEndDate = to };

    /// <summary>Delivery on one date.</summary>
    public static ShippingConditions DeliveryOn(DateTimeOffset date) => new() { ShippingType = ShippingType.Delivery, ShippingDate = date };
}

/// <summary>XRechnung data of an invoice.</summary>
public sealed class InvoiceXRechnung
{
    /// <summary>Leitweg-ID or buyer reference.</summary>
    public string BuyerReference { get; set; } = string.Empty;
}

/// <summary>Reference to the generated document.</summary>
public sealed class VoucherFiles
{
    /// <summary>Id of the generated document file.</summary>
    public Guid? DocumentFileId { get; set; }
}

/// <summary>Voucher related to the current one.</summary>
public sealed class RelatedVoucher
{
    /// <summary>Id.</summary>
    public Guid Id { get; set; }
    /// <summary>Voucher number.</summary>
    public string? VoucherNumber { get; set; }
    /// <summary>Voucher type.</summary>
    public string? VoucherType { get; set; }
}
