using Kontor.Lexware.Http;
using Kontor.Lexware.Models;

namespace Kontor.Lexware.Resources;

/// <summary>Bookkeeping vouchers (incoming invoices, sales from other systems).</summary>
public sealed class VouchersResource
{
    private const string Path = "v1/vouchers";
    private readonly LexwareConnection _connection;

    internal VouchersResource(LexwareConnection connection) => _connection = connection;

    /// <summary>Creates a bookkeeping voucher.</summary>
    public Task<ResourceReference> CreateAsync(BookkeepingVoucher voucher, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(voucher);
        return _connection.PostAsync<ResourceReference>(Path, voucher, cancellationToken);
    }

    /// <summary>Gets a bookkeeping voucher.</summary>
    public Task<BookkeepingVoucher> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        _connection.GetAsync<BookkeepingVoucher>($"{Path}/{id}", cancellationToken);

    /// <summary>Replaces a bookkeeping voucher; version must be current.</summary>
    public Task<ResourceReference> UpdateAsync(BookkeepingVoucher voucher, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(voucher);
        var id = voucher.Id ?? throw new ArgumentException("BookkeepingVoucher.Id is required for an update.", nameof(voucher));
        return _connection.PutAsync<ResourceReference>($"{Path}/{id}", voucher, cancellationToken);
    }

    /// <summary>Attaches a file (PDF, image or XML, max. 5 MB) to a bookkeeping voucher.</summary>
    public Task<FileUploadResult> AttachFileAsync(Guid voucherId, Stream content, string fileName, string? contentType = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        return _connection.UploadAsync<FileUploadResult>($"{Path}/{voucherId}/files", content, fileName, contentType, new Dictionary<string, string>(), cancellationToken);
    }
}

/// <summary>Unified list over all voucher kinds.</summary>
public sealed class VoucherListResource
{
    private const string Path = "v1/voucherlist";
    private readonly LexwareConnection _connection;

    internal VoucherListResource(LexwareConnection connection) => _connection = connection;

    /// <summary>Lists one page of vouchers.</summary>
    public Task<LexwarePage<VoucherListItem>> ListAsync(VoucherListQuery? query = null, PageRequest? page = null, CancellationToken cancellationToken = default)
    {
        query ??= new VoucherListQuery();
        page ??= new PageRequest();
        page.Validate();

        if (query.VoucherStatuses.Contains(VoucherStatus.Overdue) && query.VoucherStatuses.Count > 1)
        {
            throw new ArgumentException("The 'overdue' status cannot be combined with other statuses.", nameof(query));
        }

        var q = new Query()
            .Add("voucherType", Join(query.VoucherTypes.Select(t => t.Value)))
            .Add("voucherStatus", Join(query.VoucherStatuses.Select(s => s.Value)))
            .Add("archived", query.Archived)
            .Add("contactId", query.ContactId)
            .Add("voucherDateFrom", query.VoucherDateFrom)
            .Add("voucherDateTo", query.VoucherDateTo)
            .Add("createdDateFrom", query.CreatedDateFrom)
            .Add("createdDateTo", query.CreatedDateTo)
            .Add("updatedDateFrom", query.UpdatedDateFrom)
            .Add("updatedDateTo", query.UpdatedDateTo)
            .Add("voucherNumber", query.VoucherNumber)
            .Add("sort", query.Sort)
            .Add("page", page.Page)
            .Add("size", page.Size);
        return _connection.GetAsync<LexwarePage<VoucherListItem>>(Path + q, cancellationToken);
    }

    /// <summary>Enumerates all vouchers matching the filter (up to 10 000 entries).</summary>
    public IAsyncEnumerable<VoucherListItem> EnumerateAsync(VoucherListQuery? query = null, CancellationToken cancellationToken = default) =>
        Paging.EnumerateAsync((p, ct) => ListAsync(query, p, ct), cancellationToken: cancellationToken);

    /// <summary>Shortcut: open and overdue invoices, oldest due first.</summary>
    public IAsyncEnumerable<VoucherListItem> EnumerateOpenInvoicesAsync(CancellationToken cancellationToken = default)
    {
        var query = new VoucherListQuery { Sort = "voucherDate,ASC" };
        query.VoucherTypes.Add(VoucherType.Invoice);
        query.VoucherStatuses.Add(VoucherStatus.Open);
        return EnumerateAsync(query, cancellationToken);
    }

    private static string Join(IEnumerable<string> values)
    {
        var joined = string.Join(",", values);
        return joined.Length == 0 ? "any" : joined;
    }
}

/// <summary>File upload and download.</summary>
public sealed class FilesResource
{
    private const string Path = "v1/files";
    private readonly LexwareConnection _connection;

    internal FilesResource(LexwareConnection connection) => _connection = connection;

    /// <summary>Maximum upload size accepted by Lexware.</summary>
    public const long MaxUploadBytes = 5 * 1024 * 1024;

    /// <summary>
    /// Uploads a document for bookkeeping (PDF, JPG, PNG or XML e-invoice, max. 5 MB).
    /// Lexware creates an unchecked bookkeeping voucher from it.
    /// </summary>
    public Task<FileUploadResult> UploadVoucherAsync(Stream content, string fileName, string? contentType = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.CanSeek && content.Length > MaxUploadBytes)
        {
            throw new ArgumentException("Lexware accepts files up to 5 MB.", nameof(content));
        }

        return _connection.UploadAsync<FileUploadResult>(Path, content, fileName, contentType, new Dictionary<string, string> { ["type"] = "voucher" }, cancellationToken);
    }

    /// <summary>Downloads a file by id.</summary>
    public Task<LexwareFile> DownloadAsync(Guid id, string accept = "*/*", CancellationToken cancellationToken = default) =>
        _connection.DownloadAsync($"{Path}/{id}", accept, cancellationToken);
}

/// <summary>Payment state of vouchers.</summary>
public sealed class PaymentsResource
{
    private readonly LexwareConnection _connection;

    internal PaymentsResource(LexwareConnection connection) => _connection = connection;

    /// <summary>Gets the payment state of a voucher.</summary>
    public Task<Payment> GetAsync(Guid voucherId, CancellationToken cancellationToken = default) =>
        _connection.GetAsync<Payment>($"v1/payments/{voucherId}", cancellationToken);
}

/// <summary>Webhook subscriptions.</summary>
public sealed class EventSubscriptionsResource
{
    private const string Path = "v1/event-subscriptions";
    private readonly LexwareConnection _connection;

    internal EventSubscriptionsResource(LexwareConnection connection) => _connection = connection;

    /// <summary>
    /// Subscribes <paramref name="callbackUrl"/> to an event type. Lexware answers 409
    /// if the same subscription already exists.
    /// </summary>
    public Task<EventSubscription> CreateAsync(EventType eventType, Uri callbackUrl, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(callbackUrl);
        if (callbackUrl.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("Lexware delivers events to HTTPS endpoints only.", nameof(callbackUrl));
        }

        return _connection.PostAsync<EventSubscription>(Path, new EventSubscription { EventType = eventType, CallbackUrl = callbackUrl }, cancellationToken);
    }

    /// <summary>Gets a subscription.</summary>
    public Task<EventSubscription> GetAsync(Guid subscriptionId, CancellationToken cancellationToken = default) =>
        _connection.GetAsync<EventSubscription>($"{Path}/{subscriptionId}", cancellationToken);

    /// <summary>Lists all subscriptions of this API key.</summary>
    public async Task<IReadOnlyList<EventSubscription>> ListAsync(CancellationToken cancellationToken = default)
    {
        var result = await _connection.GetAsync<EventSubscriptionList>(Path, cancellationToken).ConfigureAwait(false);
        return result?.Content ?? [];
    }

    /// <summary>Deletes a subscription.</summary>
    public Task DeleteAsync(Guid subscriptionId, CancellationToken cancellationToken = default) =>
        _connection.DeleteAsync($"{Path}/{subscriptionId}", cancellationToken);

    /// <summary>
    /// Makes sure every given event type is subscribed for <paramref name="callbackUrl"/>.
    /// Existing subscriptions are kept; missing ones are created.
    /// </summary>
    public async Task<IReadOnlyList<EventSubscription>> EnsureAsync(Uri callbackUrl, IEnumerable<EventType> eventTypes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventTypes);
        var existing = await ListAsync(cancellationToken).ConfigureAwait(false);
        var result = new List<EventSubscription>();
        foreach (var eventType in eventTypes.Distinct())
        {
            var match = existing.FirstOrDefault(s => s.EventType == eventType && s.CallbackUrl == callbackUrl);
            result.Add(match ?? await CreateAsync(eventType, callbackUrl, cancellationToken).ConfigureAwait(false));
        }

        return result;
    }

    private sealed class EventSubscriptionList
    {
        public List<EventSubscription> Content { get; set; } = [];
    }
}

/// <summary>Recurring invoice templates (read-only).</summary>
public sealed class RecurringTemplatesResource
{
    private const string Path = "v1/recurring-templates";
    private readonly LexwareConnection _connection;

    internal RecurringTemplatesResource(LexwareConnection connection) => _connection = connection;

    /// <summary>Gets a template.</summary>
    public Task<RecurringTemplate> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        _connection.GetAsync<RecurringTemplate>($"{Path}/{id}", cancellationToken);

    /// <summary>Lists one page of templates.</summary>
    public Task<LexwarePage<RecurringTemplate>> ListAsync(PageRequest? page = null, CancellationToken cancellationToken = default)
    {
        page ??= new PageRequest();
        page.Validate();
        var q = new Query().Add("page", page.Page).Add("size", page.Size);
        return _connection.GetAsync<LexwarePage<RecurringTemplate>>(Path + q, cancellationToken);
    }
}

/// <summary>Organization settings and reference data.</summary>
public sealed class SettingsResource
{
    private readonly LexwareConnection _connection;

    internal SettingsResource(LexwareConnection connection) => _connection = connection;

    /// <summary>Profile of the organization the API key belongs to.</summary>
    public Task<Profile> GetProfileAsync(CancellationToken cancellationToken = default) =>
        _connection.GetAsync<Profile>("v1/profile", cancellationToken);

    /// <summary>Countries and their tax classification.</summary>
    public Task<List<Country>> GetCountriesAsync(CancellationToken cancellationToken = default) =>
        _connection.GetAsync<List<Country>>("v1/countries", cancellationToken);

    /// <summary>Stored payment conditions.</summary>
    public Task<List<PaymentCondition>> GetPaymentConditionsAsync(CancellationToken cancellationToken = default) =>
        _connection.GetAsync<List<PaymentCondition>>("v1/payment-conditions", cancellationToken);

    /// <summary>Posting categories for bookkeeping vouchers.</summary>
    public Task<List<PostingCategory>> GetPostingCategoriesAsync(CancellationToken cancellationToken = default) =>
        _connection.GetAsync<List<PostingCategory>>("v1/posting-categories", cancellationToken);

    /// <summary>Print layouts.</summary>
    public Task<List<PrintLayout>> GetPrintLayoutsAsync(CancellationToken cancellationToken = default) =>
        _connection.GetAsync<List<PrintLayout>>("v1/print-layouts", cancellationToken);
}
