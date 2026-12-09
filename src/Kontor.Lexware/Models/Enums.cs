using System.Text.Json.Serialization;
using Kontor.Lexware.Serialization;

namespace Kontor.Lexware.Models;

// String-backed "enums". Each type keeps unknown values instead of throwing,
// so a new value introduced by Lexware does not break existing integrations.

/// <summary>Tax treatment of a voucher (<c>taxConditions.taxType</c>).</summary>
[JsonConverter(typeof(StringValueJsonConverter<TaxType>))]
public readonly record struct TaxType(string Value) : IStringValue<TaxType>
{
    /// <summary>Prices are net, VAT is added.</summary>
    public static readonly TaxType Net = new("net");
    /// <summary>Prices include VAT.</summary>
    public static readonly TaxType Gross = new("gross");
    /// <summary>No VAT (e.g. Kleinunternehmer, §19 UStG).</summary>
    public static readonly TaxType VatFree = new("vatfree");
    /// <summary>Intra-community supply (innergemeinschaftliche Lieferung).</summary>
    public static readonly TaxType IntraCommunitySupply = new("intraCommunitySupply");
    /// <summary>Construction service according to §13b UStG.</summary>
    public static readonly TaxType ConstructionService13b = new("constructionService13b");
    /// <summary>External service according to §13b UStG.</summary>
    public static readonly TaxType ExternalService13b = new("externalService13b");
    /// <summary>Service to a third-party country.</summary>
    public static readonly TaxType ThirdPartyCountryService = new("thirdPartyCountryService");
    /// <summary>Delivery to a third-party country.</summary>
    public static readonly TaxType ThirdPartyCountryDelivery = new("thirdPartyCountryDelivery");
    /// <summary>Photovoltaic equipment with 0 % VAT (§12 Abs. 3 UStG).</summary>
    public static readonly TaxType PhotovoltaicEquipment = new("photovoltaicEquipment");

    /// <inheritdoc />
    public static TaxType From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Status of a voucher (<c>voucherStatus</c>).</summary>
[JsonConverter(typeof(StringValueJsonConverter<VoucherStatus>))]
public readonly record struct VoucherStatus(string Value) : IStringValue<VoucherStatus>
{
    /// <summary>Draft, still editable in the web app.</summary>
    public static readonly VoucherStatus Draft = new("draft");
    /// <summary>Finalized and not (fully) paid.</summary>
    public static readonly VoucherStatus Open = new("open");
    /// <summary>Open and past due date. Voucher list filter only.</summary>
    public static readonly VoucherStatus Overdue = new("overdue");
    /// <summary>Fully paid.</summary>
    public static readonly VoucherStatus Paid = new("paid");
    /// <summary>Credit note settled.</summary>
    public static readonly VoucherStatus PaidOff = new("paidoff");
    /// <summary>Cancelled.</summary>
    public static readonly VoucherStatus Voided = new("voided");
    /// <summary>Transferred via bank transfer, not yet reconciled.</summary>
    public static readonly VoucherStatus Transferred = new("transferred");
    /// <summary>Collected via SEPA direct debit, not yet reconciled.</summary>
    public static readonly VoucherStatus SepaDebit = new("sepadebit");
    /// <summary>Quotation accepted.</summary>
    public static readonly VoucherStatus Accepted = new("accepted");
    /// <summary>Quotation rejected.</summary>
    public static readonly VoucherStatus Rejected = new("rejected");
    /// <summary>Bookkeeping voucher created but not yet reviewed.</summary>
    public static readonly VoucherStatus Unchecked = new("unchecked");
    /// <summary>Voucher list filter: any status.</summary>
    public static readonly VoucherStatus Any = new("any");

    /// <inheritdoc />
    public static VoucherStatus From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Voucher type used by the voucher list (<c>/v1/voucherlist</c>).</summary>
[JsonConverter(typeof(StringValueJsonConverter<VoucherType>))]
public readonly record struct VoucherType(string Value) : IStringValue<VoucherType>
{
    /// <summary>Bookkeeping sales invoice.</summary>
    public static readonly VoucherType SalesInvoice = new("salesinvoice");
    /// <summary>Bookkeeping sales credit note.</summary>
    public static readonly VoucherType SalesCreditNote = new("salescreditnote");
    /// <summary>Bookkeeping purchase invoice.</summary>
    public static readonly VoucherType PurchaseInvoice = new("purchaseinvoice");
    /// <summary>Bookkeeping purchase credit note.</summary>
    public static readonly VoucherType PurchaseCreditNote = new("purchasecreditnote");
    /// <summary>Invoice written in Lexware Office.</summary>
    public static readonly VoucherType Invoice = new("invoice");
    /// <summary>Down payment invoice.</summary>
    public static readonly VoucherType DownPaymentInvoice = new("downpaymentinvoice");
    /// <summary>Credit note written in Lexware Office.</summary>
    public static readonly VoucherType CreditNote = new("creditnote");
    /// <summary>Order confirmation.</summary>
    public static readonly VoucherType OrderConfirmation = new("orderconfirmation");
    /// <summary>Quotation.</summary>
    public static readonly VoucherType Quotation = new("quotation");
    /// <summary>Delivery note.</summary>
    public static readonly VoucherType DeliveryNote = new("deliverynote");
    /// <summary>Voucher list filter: any type.</summary>
    public static readonly VoucherType Any = new("any");

    /// <inheritdoc />
    public static VoucherType From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Type of a line item.</summary>
[JsonConverter(typeof(StringValueJsonConverter<LineItemType>))]
public readonly record struct LineItemType(string Value) : IStringValue<LineItemType>
{
    /// <summary>Service article referenced by id.</summary>
    public static readonly LineItemType Service = new("service");
    /// <summary>Material article referenced by id.</summary>
    public static readonly LineItemType Material = new("material");
    /// <summary>Free line item without article.</summary>
    public static readonly LineItemType Custom = new("custom");
    /// <summary>Text-only line without amount.</summary>
    public static readonly LineItemType Text = new("text");

    /// <inheritdoc />
    public static LineItemType From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Kind of shipping date (<c>shippingConditions.shippingType</c>).</summary>
[JsonConverter(typeof(StringValueJsonConverter<ShippingType>))]
public readonly record struct ShippingType(string Value) : IStringValue<ShippingType>
{
    /// <summary>Service performed on a date (Leistungsdatum).</summary>
    public static readonly ShippingType Service = new("service");
    /// <summary>Service performed during a period (Leistungszeitraum).</summary>
    public static readonly ShippingType ServicePeriod = new("serviceperiod");
    /// <summary>Delivery on a date (Lieferdatum).</summary>
    public static readonly ShippingType Delivery = new("delivery");
    /// <summary>Delivery during a period.</summary>
    public static readonly ShippingType DeliveryPeriod = new("deliveryperiod");
    /// <summary>No shipping date printed.</summary>
    public static readonly ShippingType None = new("none");

    /// <inheritdoc />
    public static ShippingType From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Electronic invoice profile of an invoice (<c>electronicDocumentProfile</c>).</summary>
[JsonConverter(typeof(StringValueJsonConverter<ElectronicDocumentProfile>))]
public readonly record struct ElectronicDocumentProfile(string Value) : IStringValue<ElectronicDocumentProfile>
{
    /// <summary>Plain PDF.</summary>
    public static readonly ElectronicDocumentProfile None = new("NONE");
    /// <summary>ZUGFeRD / Factur-X with EN 16931 profile.</summary>
    public static readonly ElectronicDocumentProfile EN16931 = new("EN16931");
    /// <summary>XRechnung.</summary>
    public static readonly ElectronicDocumentProfile XRechnung = new("XRechnung");

    /// <inheritdoc />
    public static ElectronicDocumentProfile From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Article type.</summary>
[JsonConverter(typeof(StringValueJsonConverter<ArticleType>))]
public readonly record struct ArticleType(string Value) : IStringValue<ArticleType>
{
    /// <summary>Physical product.</summary>
    public static readonly ArticleType Product = new("PRODUCT");
    /// <summary>Service.</summary>
    public static readonly ArticleType Service = new("SERVICE");

    /// <inheritdoc />
    public static ArticleType From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Which article price is authoritative.</summary>
[JsonConverter(typeof(StringValueJsonConverter<LeadingPrice>))]
public readonly record struct LeadingPrice(string Value) : IStringValue<LeadingPrice>
{
    /// <summary>Net price leads, gross is calculated.</summary>
    public static readonly LeadingPrice Net = new("NET");
    /// <summary>Gross price leads, net is calculated.</summary>
    public static readonly LeadingPrice Gross = new("GROSS");

    /// <inheritdoc />
    public static LeadingPrice From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Payment status of a voucher.</summary>
[JsonConverter(typeof(StringValueJsonConverter<PaymentStatus>))]
public readonly record struct PaymentStatus(string Value) : IStringValue<PaymentStatus>
{
    /// <summary>Nothing open.</summary>
    public static readonly PaymentStatus Balanced = new("balanced");
    /// <summary>Revenue still open (customer owes money).</summary>
    public static readonly PaymentStatus OpenRevenue = new("openRevenue");
    /// <summary>Expense still open (you owe money).</summary>
    public static readonly PaymentStatus OpenExpense = new("openExpense");

    /// <inheritdoc />
    public static PaymentStatus From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Bookkeeping voucher type (<c>/v1/vouchers</c>).</summary>
[JsonConverter(typeof(StringValueJsonConverter<BookkeepingVoucherType>))]
public readonly record struct BookkeepingVoucherType(string Value) : IStringValue<BookkeepingVoucherType>
{
    /// <summary>Sales invoice from another system.</summary>
    public static readonly BookkeepingVoucherType SalesInvoice = new("salesinvoice");
    /// <summary>Sales credit note from another system.</summary>
    public static readonly BookkeepingVoucherType SalesCreditNote = new("salescreditnote");
    /// <summary>Incoming invoice.</summary>
    public static readonly BookkeepingVoucherType PurchaseInvoice = new("purchaseinvoice");
    /// <summary>Incoming credit note.</summary>
    public static readonly BookkeepingVoucherType PurchaseCreditNote = new("purchasecreditnote");

    /// <inheritdoc />
    public static BookkeepingVoucherType From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Posting category type.</summary>
[JsonConverter(typeof(StringValueJsonConverter<PostingCategoryType>))]
public readonly record struct PostingCategoryType(string Value) : IStringValue<PostingCategoryType>
{
    /// <summary>Income.</summary>
    public static readonly PostingCategoryType Income = new("income");
    /// <summary>Expense.</summary>
    public static readonly PostingCategoryType Outgo = new("outgo");

    /// <inheritdoc />
    public static PostingCategoryType From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Tax classification of a country.</summary>
[JsonConverter(typeof(StringValueJsonConverter<TaxClassification>))]
public readonly record struct TaxClassification(string Value) : IStringValue<TaxClassification>
{
    /// <summary>Germany.</summary>
    public static readonly TaxClassification Germany = new("de");
    /// <summary>EU member state.</summary>
    public static readonly TaxClassification IntraCommunity = new("intraCommunity");
    /// <summary>Non-EU country.</summary>
    public static readonly TaxClassification ThirdPartyCountry = new("thirdPartyCountry");

    /// <inheritdoc />
    public static TaxClassification From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Event type for webhooks (<c>/v1/event-subscriptions</c>).</summary>
[JsonConverter(typeof(StringValueJsonConverter<EventType>))]
public readonly record struct EventType(string Value) : IStringValue<EventType>
{
#pragma warning disable CS1591 // Names are self-explanatory
    public static readonly EventType ArticleCreated = new("article.created");
    public static readonly EventType ArticleChanged = new("article.changed");
    public static readonly EventType ArticleDeleted = new("article.deleted");
    public static readonly EventType ContactCreated = new("contact.created");
    public static readonly EventType ContactChanged = new("contact.changed");
    public static readonly EventType ContactDeleted = new("contact.deleted");
    public static readonly EventType CreditNoteCreated = new("credit-note.created");
    public static readonly EventType CreditNoteChanged = new("credit-note.changed");
    public static readonly EventType CreditNoteDeleted = new("credit-note.deleted");
    public static readonly EventType CreditNoteStatusChanged = new("credit-note.status.changed");
    public static readonly EventType DeliveryNoteCreated = new("delivery-note.created");
    public static readonly EventType DeliveryNoteChanged = new("delivery-note.changed");
    public static readonly EventType DeliveryNoteDeleted = new("delivery-note.deleted");
    public static readonly EventType DeliveryNoteStatusChanged = new("delivery-note.status.changed");
    public static readonly EventType DownPaymentInvoiceCreated = new("down-payment-invoice.created");
    public static readonly EventType DownPaymentInvoiceChanged = new("down-payment-invoice.changed");
    public static readonly EventType DownPaymentInvoiceDeleted = new("down-payment-invoice.deleted");
    public static readonly EventType DownPaymentInvoiceStatusChanged = new("down-payment-invoice.status.changed");
    public static readonly EventType DunningCreated = new("dunning.created");
    public static readonly EventType DunningChanged = new("dunning.changed");
    public static readonly EventType DunningDeleted = new("dunning.deleted");
    public static readonly EventType InvoiceCreated = new("invoice.created");
    public static readonly EventType InvoiceChanged = new("invoice.changed");
    public static readonly EventType InvoiceDeleted = new("invoice.deleted");
    public static readonly EventType InvoiceStatusChanged = new("invoice.status.changed");
    public static readonly EventType OrderConfirmationCreated = new("order-confirmation.created");
    public static readonly EventType OrderConfirmationChanged = new("order-confirmation.changed");
    public static readonly EventType OrderConfirmationDeleted = new("order-confirmation.deleted");
    public static readonly EventType OrderConfirmationStatusChanged = new("order-confirmation.status.changed");
    public static readonly EventType QuotationCreated = new("quotation.created");
    public static readonly EventType QuotationChanged = new("quotation.changed");
    public static readonly EventType QuotationDeleted = new("quotation.deleted");
    public static readonly EventType QuotationStatusChanged = new("quotation.status.changed");
    public static readonly EventType RecurringTemplateCreated = new("recurring-template.created");
    public static readonly EventType RecurringTemplateChanged = new("recurring-template.changed");
    public static readonly EventType RecurringTemplateDeleted = new("recurring-template.deleted");
    public static readonly EventType VoucherCreated = new("voucher.created");
    public static readonly EventType VoucherChanged = new("voucher.changed");
    public static readonly EventType VoucherDeleted = new("voucher.deleted");
    public static readonly EventType VoucherStatusChanged = new("voucher.status.changed");
    /// <summary>Payment state of an invoice, credit note or bookkeeping voucher changed.</summary>
    public static readonly EventType PaymentChanged = new("payment.changed");
    public static readonly EventType TokenRevoked = new("token.revoked");
#pragma warning restore CS1591

    /// <inheritdoc />
    public static EventType From(string value) => new(value);
    /// <inheritdoc />
    public override string ToString() => Value;
}
