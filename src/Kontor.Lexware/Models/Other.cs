namespace Kontor.Lexware.Models;

/// <summary>Bookkeeping voucher (<c>/v1/vouchers</c>): incoming invoices and sales from other systems.</summary>
public sealed class BookkeepingVoucher : VersionedResource
{
    /// <summary>Voucher type.</summary>
    public BookkeepingVoucherType Type { get; set; } = BookkeepingVoucherType.PurchaseInvoice;
    /// <summary>Status: on create null, <c>open</c> or <c>unchecked</c>.</summary>
    public VoucherStatus? VoucherStatus { get; set; }
    /// <summary>Number printed on the original document.</summary>
    public string? VoucherNumber { get; set; }
    /// <summary>Date of the original document.</summary>
    public DateTimeOffset VoucherDate { get; set; }
    /// <summary>Delivery or service date.</summary>
    public DateTimeOffset? ShippingDate { get; set; }
    /// <summary>Due date.</summary>
    public DateTimeOffset? DueDate { get; set; }
    /// <summary>Gross total.</summary>
    public decimal TotalGrossAmount { get; set; }
    /// <summary>Tax total.</summary>
    public decimal TotalTaxAmount { get; set; }
    /// <summary><see cref="TaxType.Net"/> or <see cref="TaxType.Gross"/>.</summary>
    public TaxType TaxType { get; set; } = TaxType.Gross;
    /// <summary>Use the collective contact instead of a specific one.</summary>
    public bool? UseCollectiveContact { get; set; }
    /// <summary>Contact name when using the collective contact.</summary>
    public string? ContactName { get; set; }
    /// <summary>Contact id.</summary>
    public Guid? ContactId { get; set; }
    /// <summary>Remark.</summary>
    public string? Remark { get; set; }
    /// <summary>Booking lines.</summary>
    public List<BookkeepingVoucherItem> VoucherItems { get; set; } = [];
    /// <summary>Ids of attached files.</summary>
    public List<Guid>? Files { get; set; }
    /// <summary>Creation time. Read-only.</summary>
    public DateTimeOffset? CreatedDate { get; set; }
    /// <summary>Last change. Read-only.</summary>
    public DateTimeOffset? UpdatedDate { get; set; }
}

/// <summary>Booking line of a bookkeeping voucher.</summary>
public sealed class BookkeepingVoucherItem
{
    /// <summary>Amount (net or gross depending on the voucher tax type).</summary>
    public decimal Amount { get; set; }
    /// <summary>Tax amount.</summary>
    public decimal TaxAmount { get; set; }
    /// <summary>Tax rate in percent.</summary>
    public decimal TaxRatePercent { get; set; }
    /// <summary>Posting category id, see <c>/v1/posting-categories</c>.</summary>
    public Guid CategoryId { get; set; }
}

/// <summary>Entry of the voucher list (<c>/v1/voucherlist</c>).</summary>
public sealed class VoucherListItem
{
    /// <summary>Voucher id.</summary>
    public Guid Id { get; set; }
    /// <summary>Voucher type.</summary>
    public VoucherType VoucherType { get; set; }
    /// <summary>Status.</summary>
    public VoucherStatus VoucherStatus { get; set; }
    /// <summary>Voucher number.</summary>
    public string? VoucherNumber { get; set; }
    /// <summary>Voucher date.</summary>
    public DateTimeOffset? VoucherDate { get; set; }
    /// <summary>Creation time.</summary>
    public DateTimeOffset? CreatedDate { get; set; }
    /// <summary>Last change.</summary>
    public DateTimeOffset? UpdatedDate { get; set; }
    /// <summary>Due date.</summary>
    public DateTimeOffset? DueDate { get; set; }
    /// <summary>Contact id.</summary>
    public Guid? ContactId { get; set; }
    /// <summary>Contact name.</summary>
    public string? ContactName { get; set; }
    /// <summary>Total amount.</summary>
    public decimal? TotalAmount { get; set; }
    /// <summary>Amount still open.</summary>
    public decimal? OpenAmount { get; set; }
    /// <summary>Currency.</summary>
    public string? Currency { get; set; }
    /// <summary>True if archived.</summary>
    public bool Archived { get; set; }
}

/// <summary>Filter for the voucher list.</summary>
public sealed class VoucherListQuery
{
    /// <summary>Voucher types. Empty means <c>any</c>.</summary>
    public IList<VoucherType> VoucherTypes { get; } = new List<VoucherType>();
    /// <summary>Statuses. Empty means <c>any</c>. <c>overdue</c> cannot be combined with other statuses.</summary>
    public IList<VoucherStatus> VoucherStatuses { get; } = new List<VoucherStatus>();
    /// <summary>Archived filter.</summary>
    public bool? Archived { get; set; }
    /// <summary>Only vouchers of this contact.</summary>
    public Guid? ContactId { get; set; }
    /// <summary>Voucher date from (inclusive).</summary>
    public DateOnly? VoucherDateFrom { get; set; }
    /// <summary>Voucher date to (inclusive).</summary>
    public DateOnly? VoucherDateTo { get; set; }
    /// <summary>Created from.</summary>
    public DateOnly? CreatedDateFrom { get; set; }
    /// <summary>Created to.</summary>
    public DateOnly? CreatedDateTo { get; set; }
    /// <summary>Updated from.</summary>
    public DateOnly? UpdatedDateFrom { get; set; }
    /// <summary>Updated to.</summary>
    public DateOnly? UpdatedDateTo { get; set; }
    /// <summary>Exact voucher number.</summary>
    public string? VoucherNumber { get; set; }
    /// <summary>Sort, e.g. <c>voucherDate,DESC</c>. Fields: voucherDate, voucherNumber, createdDate, updatedDate.</summary>
    public string? Sort { get; set; }
}

/// <summary>Payment information of a voucher (<c>/v1/payments/{voucherId}</c>).</summary>
public sealed class Payment
{
    /// <summary>Amount still open.</summary>
    public decimal OpenAmount { get; set; }
    /// <summary>Currency.</summary>
    public string? Currency { get; set; }
    /// <summary>Payment status.</summary>
    public PaymentStatus PaymentStatus { get; set; }
    /// <summary>Voucher type.</summary>
    public string? VoucherType { get; set; }
    /// <summary>Voucher status.</summary>
    public VoucherStatus? VoucherStatus { get; set; }
    /// <summary>Date the voucher was fully paid.</summary>
    public DateTimeOffset? PaidDate { get; set; }
    /// <summary>Individual payments.</summary>
    public List<PaymentItem> PaymentItems { get; set; } = [];
}

/// <summary>Single payment.</summary>
public sealed class PaymentItem
{
    /// <summary>Kind of payment, e.g. <c>manualPayment</c>, <c>bankTransfer</c>.</summary>
    public string? PaymentItemType { get; set; }
    /// <summary>Posting date.</summary>
    public DateTimeOffset? PostingDate { get; set; }
    /// <summary>Amount.</summary>
    public decimal Amount { get; set; }
    /// <summary>Currency.</summary>
    public string? Currency { get; set; }
}

/// <summary>Stored payment condition (<c>/v1/payment-conditions</c>).</summary>
public sealed class PaymentCondition
{
    /// <summary>Id.</summary>
    public Guid Id { get; set; }
    /// <summary>True for the organization default.</summary>
    public bool OrganizationDefault { get; set; }
    /// <summary>Label template.</summary>
    public string? PaymentTermLabelTemplate { get; set; }
    /// <summary>Days until due.</summary>
    public int? PaymentTermDuration { get; set; }
    /// <summary>Skonto.</summary>
    public PaymentDiscountConditions? PaymentDiscountConditions { get; set; }
}

/// <summary>Posting category (<c>/v1/posting-categories</c>).</summary>
public sealed class PostingCategory
{
    /// <summary>Id.</summary>
    public Guid Id { get; set; }
    /// <summary>Name.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>Income or expense.</summary>
    public PostingCategoryType Type { get; set; }
    /// <summary>True if a contact is required.</summary>
    public bool ContactRequired { get; set; }
    /// <summary>True if the category can be split.</summary>
    public bool SplitAllowed { get; set; }
    /// <summary>Group name.</summary>
    public string? GroupName { get; set; }
}

/// <summary>Print layout (<c>/v1/print-layouts</c>).</summary>
public sealed class PrintLayout
{
    /// <summary>Id.</summary>
    public Guid Id { get; set; }
    /// <summary>Name.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>True for the default layout.</summary>
    public bool Default { get; set; }
}

/// <summary>Country (<c>/v1/countries</c>).</summary>
public sealed class Country
{
    /// <summary>ISO 3166 alpha-2 code.</summary>
    public string CountryCode { get; set; } = string.Empty;
    /// <summary>English name.</summary>
    public string? CountryNameEN { get; set; }
    /// <summary>German name.</summary>
    public string? CountryNameDE { get; set; }
    /// <summary>Tax classification.</summary>
    public TaxClassification TaxClassification { get; set; }
}

/// <summary>Organization profile (<c>/v1/profile</c>).</summary>
public sealed class Profile
{
    /// <summary>Organization id.</summary>
    public Guid OrganizationId { get; set; }
    /// <summary>Company name.</summary>
    public string? CompanyName { get; set; }
    /// <summary>User who created the API key.</summary>
    public ProfileCreated? Created { get; set; }
    /// <summary>Connection id of the API key.</summary>
    public Guid? ConnectionId { get; set; }
    /// <summary>Default tax type.</summary>
    public TaxType? TaxType { get; set; }
    /// <summary>True if distance sales principle applies.</summary>
    public bool? DistanceSalesPrinciple { get; set; }
    /// <summary>Booked business features.</summary>
    public List<string>? BusinessFeatures { get; set; }
    /// <summary>True for Kleinunternehmer (§19 UStG).</summary>
    public bool? SmallBusiness { get; set; }
}

/// <summary>Creator of the API key.</summary>
public sealed class ProfileCreated
{
    /// <summary>User id.</summary>
    public Guid? UserId { get; set; }
    /// <summary>User name.</summary>
    public string? UserName { get; set; }
    /// <summary>User email.</summary>
    public string? UserEmail { get; set; }
    /// <summary>Creation date.</summary>
    public DateTimeOffset? Date { get; set; }
}

/// <summary>Webhook subscription (<c>/v1/event-subscriptions</c>).</summary>
public sealed class EventSubscription
{
    /// <summary>Subscription id.</summary>
    public Guid? SubscriptionId { get; set; }
    /// <summary>Organization id.</summary>
    public Guid? OrganizationId { get; set; }
    /// <summary>Creation time.</summary>
    public DateTimeOffset? CreatedDate { get; set; }
    /// <summary>Event type.</summary>
    public EventType EventType { get; set; }
    /// <summary>HTTPS endpoint that receives the events.</summary>
    public Uri? CallbackUrl { get; set; }
}

/// <summary>Response of the file upload endpoint.</summary>
public sealed class FileUploadResult
{
    /// <summary>File id.</summary>
    public Guid Id { get; set; }
    /// <summary>Bookkeeping voucher created for the file, if any.</summary>
    public Guid? VoucherId { get; set; }
}

/// <summary>Recurring invoice template (<c>/v1/recurring-templates</c>). Read-only.</summary>
public sealed class RecurringTemplate : VersionedResource
{
    /// <summary>Creation time.</summary>
    public DateTimeOffset? CreatedDate { get; set; }
    /// <summary>Last change.</summary>
    public DateTimeOffset? UpdatedDate { get; set; }
    /// <summary>Recipient.</summary>
    public VoucherAddress? Address { get; set; }
    /// <summary>Line items.</summary>
    public List<LineItem>? LineItems { get; set; }
    /// <summary>Totals.</summary>
    public TotalPrice? TotalPrice { get; set; }
    /// <summary>Tax conditions.</summary>
    public TaxConditions? TaxConditions { get; set; }
    /// <summary>Payment conditions.</summary>
    public PaymentConditions? PaymentConditions { get; set; }
    /// <summary>Title.</summary>
    public string? Title { get; set; }
    /// <summary>Recurrence settings as sent by the API.</summary>
    public RecurringTemplateSettings? RecurringTemplateSettings { get; set; }
}

/// <summary>Recurrence settings of a template.</summary>
public sealed class RecurringTemplateSettings
{
    /// <summary>Id.</summary>
    public Guid? Id { get; set; }
    /// <summary>Start date.</summary>
    public DateOnly? StartDate { get; set; }
    /// <summary>End date.</summary>
    public DateOnly? EndDate { get; set; }
    /// <summary>True to finalize generated invoices.</summary>
    public bool? Finalize { get; set; }
    /// <summary>Shipping type of generated invoices.</summary>
    public ShippingType? ShippingType { get; set; }
    /// <summary>Execution interval, e.g. <c>MONTHLY</c>.</summary>
    public string? ExecutionInterval { get; set; }
    /// <summary>Next execution date.</summary>
    public DateOnly? NextExecutionDate { get; set; }
    /// <summary>Last execution date.</summary>
    public DateOnly? LastExecutionDate { get; set; }
    /// <summary>Status of the last execution.</summary>
    public string? ExecutionStatus { get; set; }
}
