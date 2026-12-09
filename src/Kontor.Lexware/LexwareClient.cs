using System.Net.Http.Headers;
using System.Reflection;
using Kontor.Lexware.Http;
using Kontor.Lexware.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Kontor.Lexware;

/// <summary>Entry point to the Lexware Office Public API.</summary>
public interface ILexwareClient
{
    /// <summary>Customers and vendors.</summary>
    ContactsResource Contacts { get; }
    /// <summary>Products and services.</summary>
    ArticlesResource Articles { get; }
    /// <summary>Invoices.</summary>
    InvoicesResource Invoices { get; }
    /// <summary>Credit notes.</summary>
    CreditNotesResource CreditNotes { get; }
    /// <summary>Quotations.</summary>
    QuotationsResource Quotations { get; }
    /// <summary>Order confirmations.</summary>
    OrderConfirmationsResource OrderConfirmations { get; }
    /// <summary>Delivery notes.</summary>
    DeliveryNotesResource DeliveryNotes { get; }
    /// <summary>Dunnings.</summary>
    DunningsResource Dunnings { get; }
    /// <summary>Down payment invoices.</summary>
    DownPaymentInvoicesResource DownPaymentInvoices { get; }
    /// <summary>Bookkeeping vouchers.</summary>
    VouchersResource Vouchers { get; }
    /// <summary>Unified voucher list.</summary>
    VoucherListResource VoucherList { get; }
    /// <summary>File upload and download.</summary>
    FilesResource Files { get; }
    /// <summary>Payment state.</summary>
    PaymentsResource Payments { get; }
    /// <summary>Webhook subscriptions.</summary>
    EventSubscriptionsResource EventSubscriptions { get; }
    /// <summary>Recurring templates.</summary>
    RecurringTemplatesResource RecurringTemplates { get; }
    /// <summary>Profile and reference data.</summary>
    SettingsResource Settings { get; }
}

/// <summary>Client for the Lexware Office Public API.</summary>
/// <example>
/// <code>
/// using var lexware = new LexwareClient(Environment.GetEnvironmentVariable("LEXWARE_API_KEY")!);
/// var profile = await lexware.Settings.GetProfileAsync();
/// </code>
/// </example>
public sealed class LexwareClient : ILexwareClient, IDisposable
{
    private readonly HttpClient? _ownedHttpClient;

    /// <summary>Creates a standalone client with its own HTTP pipeline.</summary>
    /// <param name="apiKey">Lexware Office API key.</param>
    public LexwareClient(string apiKey)
        : this(new LexwareClientOptions { ApiKey = apiKey })
    {
    }

    /// <summary>Creates a standalone client with its own HTTP pipeline.</summary>
    public LexwareClient(LexwareClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

#pragma warning disable CA2000 // Ownership of the handler chain passes to HttpClient
        var pipeline = CreatePipeline(options, RateLimiterRegistry.Shared, new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            AutomaticDecompression = System.Net.DecompressionMethods.All,
        });
#pragma warning restore CA2000
        _ownedHttpClient = new HttpClient(pipeline, disposeHandler: true);
        Configure(_ownedHttpClient, options);
        (Contacts, Articles, Invoices, CreditNotes, Quotations, OrderConfirmations, DeliveryNotes, Dunnings,
            DownPaymentInvoices, Vouchers, VoucherList, Files, Payments, EventSubscriptions, RecurringTemplates, Settings)
            = CreateResources(new LexwareConnection(_ownedHttpClient, options.AppAddress));
    }

    /// <summary>
    /// Creates a client on top of an existing <see cref="HttpClient"/>. The HTTP client must
    /// already contain the rate limiting and retry handlers (see <c>AddLexwareClient</c>).
    /// </summary>
    [ActivatorUtilitiesConstructor]
    public LexwareClient(HttpClient httpClient, IOptions<LexwareClientOptions> options)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        var value = options.Value;
        value.Validate();
        Configure(httpClient, value);
        (Contacts, Articles, Invoices, CreditNotes, Quotations, OrderConfirmations, DeliveryNotes, Dunnings,
            DownPaymentInvoices, Vouchers, VoucherList, Files, Payments, EventSubscriptions, RecurringTemplates, Settings)
            = CreateResources(new LexwareConnection(httpClient, value.AppAddress));
    }

    /// <inheritdoc />
    public ContactsResource Contacts { get; }
    /// <inheritdoc />
    public ArticlesResource Articles { get; }
    /// <inheritdoc />
    public InvoicesResource Invoices { get; }
    /// <inheritdoc />
    public CreditNotesResource CreditNotes { get; }
    /// <inheritdoc />
    public QuotationsResource Quotations { get; }
    /// <inheritdoc />
    public OrderConfirmationsResource OrderConfirmations { get; }
    /// <inheritdoc />
    public DeliveryNotesResource DeliveryNotes { get; }
    /// <inheritdoc />
    public DunningsResource Dunnings { get; }
    /// <inheritdoc />
    public DownPaymentInvoicesResource DownPaymentInvoices { get; }
    /// <inheritdoc />
    public VouchersResource Vouchers { get; }
    /// <inheritdoc />
    public VoucherListResource VoucherList { get; }
    /// <inheritdoc />
    public FilesResource Files { get; }
    /// <inheritdoc />
    public PaymentsResource Payments { get; }
    /// <inheritdoc />
    public EventSubscriptionsResource EventSubscriptions { get; }
    /// <inheritdoc />
    public RecurringTemplatesResource RecurringTemplates { get; }
    /// <inheritdoc />
    public SettingsResource Settings { get; }

    /// <inheritdoc />
    public void Dispose() => _ownedHttpClient?.Dispose();

    internal static HttpMessageHandler CreatePipeline(LexwareClientOptions options, RateLimiterRegistry registry, HttpMessageHandler inner)
    {
        // Retry is outermost so that every retry attempt waits for its own rate-limit token.
        return new RetryHandler(options.MaxRetries, options.RetryBaseDelay)
        {
            InnerHandler = new RateLimitingHandler(registry, options.RequestsPerSecond)
            {
                InnerHandler = inner,
            },
        };
    }

    internal static void Configure(HttpClient httpClient, LexwareClientOptions options)
    {
        httpClient.BaseAddress ??= options.BaseAddress;
        httpClient.Timeout = options.Timeout;
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        httpClient.DefaultRequestHeaders.UserAgent.Clear();
        httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Kontor.Lexware", LibraryVersion));
        if (!string.IsNullOrWhiteSpace(options.UserAgent))
        {
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
        }
    }

    private static string LibraryVersion { get; } =
        typeof(LexwareClient).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "0.0.0";

    private static (
        ContactsResource, ArticlesResource, InvoicesResource, CreditNotesResource, QuotationsResource,
        OrderConfirmationsResource, DeliveryNotesResource, DunningsResource, DownPaymentInvoicesResource,
        VouchersResource, VoucherListResource, FilesResource, PaymentsResource, EventSubscriptionsResource,
        RecurringTemplatesResource, SettingsResource) CreateResources(LexwareConnection c) =>
        (new(c), new(c), new(c), new(c), new(c), new(c), new(c), new(c), new(c), new(c), new(c), new(c), new(c), new(c), new(c), new(c));
}
