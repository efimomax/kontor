using Kontor.Lexware.Http;
using Kontor.Lexware.Models;

namespace Kontor.Lexware.Resources;

/// <summary>Filter for the contact list.</summary>
public sealed class ContactQuery
{
    /// <summary>Email address, substring match. At least 3 characters.</summary>
    public string? Email { get; set; }
    /// <summary>Name, substring match. At least 3 characters.</summary>
    public string? Name { get; set; }
    /// <summary>Customer or vendor number.</summary>
    public int? Number { get; set; }
    /// <summary>Only customers (true) or only non-customers (false).</summary>
    public bool? Customer { get; set; }
    /// <summary>Only vendors (true) or only non-vendors (false).</summary>
    public bool? Vendor { get; set; }
}

/// <summary>Customers and vendors.</summary>
public sealed class ContactsResource
{
    private const string Path = "v1/contacts";
    private readonly LexwareConnection _connection;

    internal ContactsResource(LexwareConnection connection) => _connection = connection;

    /// <summary>Creates a contact.</summary>
    public Task<ResourceReference> CreateAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contact);
        return _connection.PostAsync<ResourceReference>(Path, contact, cancellationToken);
    }

    /// <summary>Gets a contact by id.</summary>
    public Task<Contact> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        _connection.GetAsync<Contact>($"{Path}/{id}", cancellationToken);

    /// <summary>
    /// Replaces a contact. <see cref="VersionedResource.Version"/> must be the current version,
    /// otherwise <see cref="LexwareConflictException"/> is thrown.
    /// </summary>
    public Task<ResourceReference> UpdateAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contact);
        var id = contact.Id ?? throw new ArgumentException("Contact.Id is required for an update.", nameof(contact));
        return _connection.PutAsync<ResourceReference>($"{Path}/{id}", contact, cancellationToken);
    }

    /// <summary>
    /// Loads the contact, applies <paramref name="change"/> and saves it, retrying when
    /// another client changed the contact in between.
    /// </summary>
    public async Task<ResourceReference> ModifyAsync(Guid id, Action<Contact> change, int maxAttempts = 3, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        for (var attempt = 1; ; attempt++)
        {
            var contact = await GetAsync(id, cancellationToken).ConfigureAwait(false);
            change(contact);
            try
            {
                return await UpdateAsync(contact, cancellationToken).ConfigureAwait(false);
            }
            catch (LexwareConflictException) when (attempt < maxAttempts)
            {
                // Version changed concurrently; reload and apply again.
            }
        }
    }

    /// <summary>Lists one page of contacts.</summary>
    public Task<LexwarePage<Contact>> ListAsync(ContactQuery? query = null, PageRequest? page = null, CancellationToken cancellationToken = default)
    {
        page ??= new PageRequest();
        page.Validate();
        var q = new Query()
            .Add("email", query?.Email)
            .Add("name", query?.Name)
            .Add("number", query?.Number)
            .Add("customer", query?.Customer)
            .Add("vendor", query?.Vendor)
            .Add("page", page.Page)
            .Add("size", page.Size);
        return _connection.GetAsync<LexwarePage<Contact>>(Path + q, cancellationToken);
    }

    /// <summary>Enumerates all contacts matching the filter.</summary>
    public IAsyncEnumerable<Contact> EnumerateAsync(ContactQuery? query = null, CancellationToken cancellationToken = default) =>
        Paging.EnumerateAsync((p, ct) => ListAsync(query, p, ct), cancellationToken: cancellationToken);

    /// <summary>Web app link that opens the contact.</summary>
    public Uri GetViewUrl(Guid id) => new(_connection.AppAddress, $"permalink/contacts/view/{id}");
}
