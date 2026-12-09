using System.Text.Json.Serialization;

namespace Kontor.Lexware.Models;

/// <summary>Response of create and update calls.</summary>
public sealed class ResourceReference
{
    /// <summary>Id of the created or updated resource.</summary>
    public Guid Id { get; set; }

    /// <summary>Absolute URI of the resource.</summary>
    public Uri? ResourceUri { get; set; }

    /// <summary>Creation time.</summary>
    public DateTimeOffset? CreatedDate { get; set; }

    /// <summary>Last change.</summary>
    public DateTimeOffset? UpdatedDate { get; set; }

    /// <summary>Version for optimistic locking.</summary>
    public int Version { get; set; }
}

/// <summary>One page of a paged listing.</summary>
public sealed class LexwarePage<T>
{
    /// <summary>Items on this page.</summary>
    public List<T> Content { get; set; } = [];

    /// <summary>True if this is the first page.</summary>
    public bool First { get; set; }

    /// <summary>True if this is the last page.</summary>
    public bool Last { get; set; }

    /// <summary>Total number of pages.</summary>
    public int TotalPages { get; set; }

    /// <summary>Total number of items over all pages.</summary>
    public long TotalElements { get; set; }

    /// <summary>Number of items on this page.</summary>
    public int NumberOfElements { get; set; }

    /// <summary>Requested page size.</summary>
    public int Size { get; set; }

    /// <summary>Zero-based page number.</summary>
    public int Number { get; set; }
}

/// <summary>Paging parameters for list calls.</summary>
/// <param name="Page">Zero-based page number.</param>
/// <param name="Size">Page size, 1–250. Lexware default is 25.</param>
public sealed record PageRequest(int Page = 0, int Size = 25)
{
    /// <summary>Largest page size accepted by Lexware.</summary>
    public const int MaxSize = 250;

    internal void Validate()
    {
        if (Page < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Page), "Page must not be negative.");
        }

        if (Size is < 1 or > MaxSize)
        {
            throw new ArgumentOutOfRangeException(nameof(Size), $"Size must be between 1 and {MaxSize}.");
        }
    }
}

/// <summary>Binary file returned by a download endpoint.</summary>
/// <param name="Content">File bytes.</param>
/// <param name="ContentType">MIME type, e.g. <c>application/pdf</c> or <c>application/xml</c>.</param>
/// <param name="FileName">File name from the Content-Disposition header, if present.</param>
public sealed record LexwareFile(byte[] Content, string ContentType, string? FileName);

/// <summary>Postal address used in contacts.</summary>
public sealed class ContactAddress
{
    /// <summary>Address supplement, e.g. "c/o" or building.</summary>
    public string? Supplement { get; set; }
    /// <summary>Street and house number.</summary>
    public string? Street { get; set; }
    /// <summary>Postal code.</summary>
    public string? Zip { get; set; }
    /// <summary>City.</summary>
    public string? City { get; set; }
    /// <summary>ISO 3166 alpha-2 country code, e.g. <c>DE</c>.</summary>
    public string? CountryCode { get; set; }
}

/// <summary>Monetary amount with currency.</summary>
public sealed class UnitPrice
{
    /// <summary>Currency, currently always <c>EUR</c>.</summary>
    public string Currency { get; set; } = "EUR";

    /// <summary>Net amount. Required for <see cref="TaxType.Net"/> vouchers.</summary>
    public decimal? NetAmount { get; set; }

    /// <summary>Gross amount. Required for <see cref="TaxType.Gross"/> vouchers.</summary>
    public decimal? GrossAmount { get; set; }

    /// <summary>Tax rate in percent: 0, 7 or 19 for Germany.</summary>
    public decimal TaxRatePercentage { get; set; }
}

/// <summary>Version-carrying base for resources that support PUT.</summary>
public abstract class VersionedResource
{
    /// <summary>Resource id. Null for new resources.</summary>
    [JsonPropertyOrder(-10)]
    public Guid? Id { get; set; }

    /// <summary>Organization the resource belongs to.</summary>
    [JsonPropertyOrder(-9)]
    public Guid? OrganizationId { get; set; }

    /// <summary>Version for optimistic locking. Must be sent unchanged with PUT.</summary>
    [JsonPropertyOrder(-8)]
    public int Version { get; set; }
}
