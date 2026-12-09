using System.Text.Json;
using Kontor.Lexware.Models;
using Kontor.Lexware.Serialization;

namespace Kontor.Lexware.Tests;

public class SerializationTests
{
    [Fact]
    public void Invoice_is_serialized_with_wire_names_and_without_nulls()
    {
        var invoice = new Invoice
        {
            VoucherDate = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.FromHours(1)),
            Address = VoucherAddress.ForContact(Guid.Parse("be9475f4-ef80-442b-8ab9-3ab8b1a2aeb9")),
            ShippingConditions = ShippingConditions.ServiceOn(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(1))),
            TaxConditions = new TaxConditions { TaxType = TaxType.Net },
            PaymentConditions = PaymentConditions.DueIn(14),
            XRechnung = new InvoiceXRechnung { BuyerReference = "04011000-1234512345-35" },
        };
        invoice.LineItems.Add(LineItem.CustomNet("Beratung", 7.5m, "Stunde", 95m, 19));

        var json = JsonSerializer.Serialize(invoice, LexwareJson.Options);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal("net", root.GetProperty("taxConditions").GetProperty("taxType").GetString());
        Assert.Equal("service", root.GetProperty("shippingConditions").GetProperty("shippingType").GetString());
        Assert.Equal("custom", root.GetProperty("lineItems")[0].GetProperty("type").GetString());
        Assert.Equal(95m, root.GetProperty("lineItems")[0].GetProperty("unitPrice").GetProperty("netAmount").GetDecimal());
        Assert.Equal("04011000-1234512345-35", root.GetProperty("xRechnung").GetProperty("buyerReference").GetString());
        Assert.Equal("EUR", root.GetProperty("totalPrice").GetProperty("currency").GetString());
        Assert.False(root.TryGetProperty("id", out _));
        Assert.False(root.TryGetProperty("voucherNumber", out _));
        Assert.False(root.GetProperty("lineItems")[0].GetProperty("unitPrice").TryGetProperty("grossAmount", out _));
    }

    [Fact]
    public void Unknown_enum_values_are_preserved()
    {
        const string json = """{ "taxType": "someFutureTaxType" }""";
        var conditions = JsonSerializer.Deserialize<TaxConditions>(json, LexwareJson.Options)!;

        Assert.Equal("someFutureTaxType", conditions.TaxType.Value);
        Assert.NotEqual(TaxType.Net, conditions.TaxType);
        Assert.Contains("someFutureTaxType", JsonSerializer.Serialize(conditions, LexwareJson.Options), StringComparison.Ordinal);
    }

    [Fact]
    public void Contact_display_name_is_not_serialized()
    {
        var contact = Contact.CompanyCustomer("Muster GmbH");
        var json = JsonSerializer.Serialize(contact, LexwareJson.Options);

        Assert.Equal("Muster GmbH", contact.DisplayName);
        Assert.DoesNotContain("displayName", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"customer\":{}", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Contact_from_api_sample_is_read()
    {
        const string json = """
            {
              "id": "e9066f04-8cc7-4616-93f8-ac9ecc8479c8",
              "organizationId": "aa93e8a8-2aa3-470b-b914-caad8a255dd8",
              "version": 3,
              "roles": { "customer": { "number": 10307 } },
              "person": { "salutation": "Frau", "firstName": "Inge", "lastName": "Musterfrau" },
              "addresses": { "billing": [ { "street": "Musterstraße 1", "zip": "57299", "city": "Burbach", "countryCode": "DE" } ] },
              "emailAddresses": { "business": [ "inge@example.org" ] },
              "archived": false
            }
            """;
        var contact = JsonSerializer.Deserialize<Contact>(json, LexwareJson.Options)!;

        Assert.Equal(3, contact.Version);
        Assert.Equal(10307, contact.Roles.Customer!.Number);
        Assert.Equal("Inge Musterfrau", contact.DisplayName);
        Assert.Equal("Burbach", contact.Addresses!.Billing![0].City);
    }
}
