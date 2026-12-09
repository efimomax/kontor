using System.ComponentModel;
using Kontor.Lexware.Models;
using Kontor.Lexware.Resources;
using ModelContextProtocol.Server;

namespace Kontor.Lexware.Mcp;

/// <summary>Line item passed to <see cref="LexwareWriteTools.CreateInvoiceDraftAsync"/>.</summary>
internal sealed class InvoiceLineInput
{
    [Description("Name of the service or product")]
    public string Name { get; set; } = string.Empty;

    [Description("Optional longer description")]
    public string? Description { get; set; }

    [Description("Quantity, e.g. 1 or 7.5")]
    public decimal Quantity { get; set; } = 1;

    [Description("Unit, e.g. Stunde, Stück, Pauschale")]
    public string UnitName { get; set; } = "Stück";

    [Description("Net price per unit in EUR")]
    public decimal NetPrice { get; set; }

    [Description("VAT rate in percent: 19, 7 or 0")]
    public decimal TaxRate { get; set; } = 19;
}

/// <summary>
/// Tools that create data. Invoices are always created as drafts: a person reviews and
/// finalizes them in Lexware Office, because finalizing assigns a legally binding number.
/// Disabled when LEXWARE_MCP_READONLY=true.
/// </summary>
[McpServerToolType]
internal sealed class LexwareWriteTools(ILexwareClient lexware)
{
    [McpServerTool(Name = "lexware_create_invoice_draft", Title = "Create invoice draft", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    [Description("Creates an invoice DRAFT for an existing contact with net prices. The draft is not sent and gets no invoice number; the returned link opens it in Lexware Office for review and finalization.")]
    public async Task<object> CreateInvoiceDraftAsync(
        [Description("Contact id (UUID) of the customer; search with lexware_search_contacts first")] Guid contactId,
        [Description("Line items")] List<InvoiceLineInput> lineItems,
        [Description("Service date (Leistungsdatum), yyyy-MM-dd. Default: today")] string? serviceDate = null,
        [Description("End of service period, yyyy-MM-dd. If set, a service period is used")] string? serviceEndDate = null,
        [Description("Payment term in days, e.g. 14")] int paymentTermDays = 14,
        [Description("Text above the line items")] string? introduction = null,
        [Description("Text below the line items")] string? remark = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lineItems);
        if (lineItems.Count == 0)
        {
            throw new ArgumentException("At least one line item is required.", nameof(lineItems));
        }

        var profile = await lexware.Settings.GetProfileAsync(cancellationToken);
        var start = ToDate(LexwareReadTools.ParseDate(serviceDate) ?? DateOnly.FromDateTime(DateTime.Today));
        var end = LexwareReadTools.ParseDate(serviceEndDate);

        var invoice = new Invoice
        {
            VoucherDate = ToDate(DateOnly.FromDateTime(DateTime.Today)),
            Address = VoucherAddress.ForContact(contactId),
            TaxConditions = new TaxConditions { TaxType = profile.SmallBusiness == true ? TaxType.VatFree : TaxType.Net },
            ShippingConditions = end is null
                ? ShippingConditions.ServiceOn(start)
                : ShippingConditions.ServiceBetween(start, ToDate(end.Value)),
            PaymentConditions = PaymentConditions.DueIn(paymentTermDays),
            Title = "Rechnung",
            Introduction = introduction,
            Remark = remark,
        };

        foreach (var line in lineItems)
        {
            var taxRate = profile.SmallBusiness == true ? 0 : line.TaxRate;
            invoice.LineItems.Add(LineItem.CustomNet(line.Name, line.Quantity, line.UnitName, line.NetPrice, taxRate, line.Description));
        }

        var created = await lexware.Invoices.CreateAsync(invoice, CreateOptions.Draft, cancellationToken);
        return new
        {
            created.Id,
            Status = "draft",
            ReviewAndFinalize = lexware.Invoices.GetEditUrl(created.Id),
            Note = "Draft only. Review and finalize it in Lexware Office.",
        };
    }

    [McpServerTool(Name = "lexware_create_contact", Title = "Create contact", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    [Description("Creates a customer (default) or vendor. Give either companyName or lastName. Search first to avoid duplicates.")]
    public async Task<object> CreateContactAsync(
        [Description("Company name (for business contacts)")] string? companyName = null,
        [Description("First name (for private persons or the company contact person)")] string? firstName = null,
        [Description("Last name (for private persons or the company contact person)")] string? lastName = null,
        [Description("Email address")] string? email = null,
        [Description("Street and house number")] string? street = null,
        [Description("Postal code")] string? zip = null,
        [Description("City")] string? city = null,
        [Description("ISO country code, default DE")] string countryCode = "DE",
        [Description("VAT id (USt-IdNr.)")] string? vatId = null,
        [Description("true to create a vendor instead of a customer")] bool vendor = false,
        CancellationToken cancellationToken = default)
    {
        Contact contact;
        if (!string.IsNullOrWhiteSpace(companyName))
        {
            contact = vendor ? Contact.CompanyVendor(companyName) : Contact.CompanyCustomer(companyName);
            contact.Company!.VatRegistrationId = vatId;
            if (!string.IsNullOrWhiteSpace(lastName))
            {
                contact.Company.ContactPersons = [new CompanyContactPerson { FirstName = firstName, LastName = lastName, EmailAddress = email, Primary = true }];
            }
        }
        else if (!string.IsNullOrWhiteSpace(lastName))
        {
            contact = Contact.PersonCustomer(lastName, firstName);
            if (vendor)
            {
                contact.Roles = new ContactRoles { Vendor = new ContactRole() };
            }
        }
        else
        {
            throw new ArgumentException("Either companyName or lastName is required.");
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            contact.EmailAddresses = new ContactEmailAddresses { Business = [email] };
        }

        if (!string.IsNullOrWhiteSpace(street) || !string.IsNullOrWhiteSpace(city))
        {
            contact.Addresses = new ContactAddresses
            {
                Billing = [new ContactAddress { Street = street, Zip = zip, City = city, CountryCode = countryCode.ToUpperInvariant() }],
            };
        }

        var created = await lexware.Contacts.CreateAsync(contact, cancellationToken);
        return new { created.Id, OpenInLexware = lexware.Contacts.GetViewUrl(created.Id) };
    }

    private static DateTimeOffset ToDate(DateOnly date)
    {
        // Lexware expects local German dates; noon avoids day shifts across time zones.
        var local = date.ToDateTime(new TimeOnly(12, 0));
        var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        return new DateTimeOffset(local, berlin.GetUtcOffset(local));
    }
}
