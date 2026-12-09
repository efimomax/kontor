// Demo against a real Lexware Office account.
// Usage: LEXWARE_API_KEY=... dotnet run --project samples/Kontor.Lexware.Sample [--create-draft]

using Kontor.Lexware;
using Kontor.Lexware.Models;
using Kontor.Lexware.Resources;

var apiKey = Environment.GetEnvironmentVariable("LEXWARE_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("Set LEXWARE_API_KEY first.");
    return 1;
}

using var lexware = new LexwareClient(apiKey);

var profile = await lexware.Settings.GetProfileAsync();
Console.WriteLine($"Connected to: {profile.CompanyName} (tax type {profile.TaxType}, Kleinunternehmer: {profile.SmallBusiness})");

Console.WriteLine();
Console.WriteLine("Open invoices:");
decimal total = 0;
await foreach (var invoice in lexware.VoucherList.EnumerateOpenInvoicesAsync())
{
    var overdue = invoice.DueDate < DateTimeOffset.Now ? " OVERDUE" : string.Empty;
    Console.WriteLine($"  {invoice.VoucherNumber,-12} {invoice.ContactName,-30} {invoice.OpenAmount,10:N2} {invoice.Currency} due {invoice.DueDate:dd.MM.yyyy}{overdue}");
    total += invoice.OpenAmount ?? 0;
}

Console.WriteLine($"  Total open: {total:N2} EUR");

if (args.Contains("--create-draft"))
{
    var customers = await lexware.Contacts.ListAsync(new ContactQuery { Customer = true }, new PageRequest(0, 1));
    if (customers.Content.Count == 0)
    {
        Console.WriteLine("No customer found for the draft.");
        return 0;
    }

    var customer = customers.Content[0];
    var draft = new Invoice
    {
        VoucherDate = DateTimeOffset.Now,
        Address = VoucherAddress.ForContact(customer.Id!.Value),
        TaxConditions = new TaxConditions { TaxType = profile.SmallBusiness == true ? TaxType.VatFree : TaxType.Net },
        ShippingConditions = ShippingConditions.ServiceOn(DateTimeOffset.Now),
        PaymentConditions = PaymentConditions.DueIn(14),
        Title = "Rechnung",
        Introduction = "Testentwurf, bitte nicht versenden.",
    };
    draft.LineItems.Add(LineItem.CustomNet("Softwareentwicklung", 1, "Stunde", 1m, profile.SmallBusiness == true ? 0 : 19));

    var created = await lexware.Invoices.CreateAsync(draft, CreateOptions.Draft);
    Console.WriteLine();
    Console.WriteLine($"Draft created for {customer.DisplayName}: {lexware.Invoices.GetEditUrl(created.Id)}");
}

return 0;
