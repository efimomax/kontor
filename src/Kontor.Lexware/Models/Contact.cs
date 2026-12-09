using System.Text.Json.Serialization;

namespace Kontor.Lexware.Models;

/// <summary>Customer and/or vendor (<c>/v1/contacts</c>).</summary>
public sealed class Contact : VersionedResource
{
    /// <summary>Roles. At least one of customer or vendor is required.</summary>
    public ContactRoles Roles { get; set; } = new();

    /// <summary>Company data. Either <see cref="Company"/> or <see cref="Person"/> is set.</summary>
    public ContactCompany? Company { get; set; }

    /// <summary>Private person data.</summary>
    public ContactPerson? Person { get; set; }

    /// <summary>Billing and shipping addresses.</summary>
    public ContactAddresses? Addresses { get; set; }

    /// <summary>XRechnung data used when invoices for this contact are e-invoices.</summary>
    public ContactXRechnung? XRechnung { get; set; }

    /// <summary>Email addresses grouped by kind.</summary>
    public ContactEmailAddresses? EmailAddresses { get; set; }

    /// <summary>Phone numbers grouped by kind.</summary>
    public ContactPhoneNumbers? PhoneNumbers { get; set; }

    /// <summary>Internal note, max. 1000 characters.</summary>
    public string? Note { get; set; }

    /// <summary>True if the contact is archived. Read-only.</summary>
    public bool Archived { get; set; }

    /// <summary>Display name: company name or "first last".</summary>
    [JsonIgnore]
    public string DisplayName =>
        Company?.Name
        ?? string.Join(" ", new[] { Person?.FirstName, Person?.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));

    /// <summary>Creates a company customer.</summary>
    public static Contact CompanyCustomer(string name) => new()
    {
        Roles = new ContactRoles { Customer = new ContactRole() },
        Company = new ContactCompany { Name = name },
    };

    /// <summary>Creates a private customer.</summary>
    public static Contact PersonCustomer(string lastName, string? firstName = null, string? salutation = null) => new()
    {
        Roles = new ContactRoles { Customer = new ContactRole() },
        Person = new ContactPerson { LastName = lastName, FirstName = firstName, Salutation = salutation },
    };

    /// <summary>Creates a company vendor.</summary>
    public static Contact CompanyVendor(string name) => new()
    {
        Roles = new ContactRoles { Vendor = new ContactRole() },
        Company = new ContactCompany { Name = name },
    };
}

/// <summary>Contact roles.</summary>
public sealed class ContactRoles
{
    /// <summary>Customer role, if the contact is a customer.</summary>
    public ContactRole? Customer { get; set; }

    /// <summary>Vendor role, if the contact is a vendor.</summary>
    public ContactRole? Vendor { get; set; }
}

/// <summary>A single role with its number.</summary>
public sealed class ContactRole
{
    /// <summary>Customer or vendor number assigned by Lexware. Read-only.</summary>
    public int? Number { get; set; }
}

/// <summary>Company data of a contact.</summary>
public sealed class ContactCompany
{
    /// <summary>Company name.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>Tax number (Steuernummer).</summary>
    public string? TaxNumber { get; set; }
    /// <summary>VAT id (USt-IdNr.).</summary>
    public string? VatRegistrationId { get; set; }
    /// <summary>Allows tax-free invoices for this company (intra-community supply etc.).</summary>
    public bool? AllowTaxFreeInvoices { get; set; }
    /// <summary>Contact persons.</summary>
    public List<CompanyContactPerson>? ContactPersons { get; set; }
}

/// <summary>Contact person at a company.</summary>
public sealed class CompanyContactPerson
{
    /// <summary>Salutation, e.g. "Herr" or "Frau".</summary>
    public string? Salutation { get; set; }
    /// <summary>First name.</summary>
    public string? FirstName { get; set; }
    /// <summary>Last name.</summary>
    public string LastName { get; set; } = string.Empty;
    /// <summary>Marks the primary contact person.</summary>
    public bool? Primary { get; set; }
    /// <summary>Email address.</summary>
    public string? EmailAddress { get; set; }
    /// <summary>Phone number.</summary>
    public string? PhoneNumber { get; set; }
}

/// <summary>Private person data of a contact.</summary>
public sealed class ContactPerson
{
    /// <summary>Salutation, e.g. "Herr" or "Frau".</summary>
    public string? Salutation { get; set; }
    /// <summary>First name.</summary>
    public string? FirstName { get; set; }
    /// <summary>Last name.</summary>
    public string LastName { get; set; } = string.Empty;
}

/// <summary>Addresses of a contact.</summary>
public sealed class ContactAddresses
{
    /// <summary>Billing addresses. The first one is used on vouchers.</summary>
    public List<ContactAddress>? Billing { get; set; }
    /// <summary>Shipping addresses.</summary>
    public List<ContactAddress>? Shipping { get; set; }
}

/// <summary>XRechnung data of a contact.</summary>
public sealed class ContactXRechnung
{
    /// <summary>Leitweg-ID of the public authority or buyer reference.</summary>
    public string? BuyerReference { get; set; }
    /// <summary>Your supplier number at this customer.</summary>
    public string? VendorNumberAtCustomer { get; set; }
}

/// <summary>Email addresses of a contact.</summary>
public sealed class ContactEmailAddresses
{
    /// <summary>Business addresses.</summary>
    public List<string>? Business { get; set; }
    /// <summary>Office addresses.</summary>
    public List<string>? Office { get; set; }
    /// <summary>Private addresses.</summary>
    public List<string>? Private { get; set; }
    /// <summary>Other addresses.</summary>
    public List<string>? Other { get; set; }
}

/// <summary>Phone numbers of a contact.</summary>
public sealed class ContactPhoneNumbers
{
    /// <summary>Business numbers.</summary>
    public List<string>? Business { get; set; }
    /// <summary>Office numbers.</summary>
    public List<string>? Office { get; set; }
    /// <summary>Mobile numbers.</summary>
    public List<string>? Mobile { get; set; }
    /// <summary>Private numbers.</summary>
    public List<string>? Private { get; set; }
    /// <summary>Fax numbers.</summary>
    public List<string>? Fax { get; set; }
    /// <summary>Other numbers.</summary>
    public List<string>? Other { get; set; }
}
