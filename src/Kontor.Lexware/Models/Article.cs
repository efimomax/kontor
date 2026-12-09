namespace Kontor.Lexware.Models;

/// <summary>Product or service (<c>/v1/articles</c>).</summary>
public sealed class Article : VersionedResource
{
    /// <summary>Creation time. Read-only.</summary>
    public DateTimeOffset? CreatedDate { get; set; }
    /// <summary>Last change. Read-only.</summary>
    public DateTimeOffset? UpdatedDate { get; set; }
    /// <summary>True if archived. Read-only.</summary>
    public bool Archived { get; set; }
    /// <summary>Title shown on vouchers.</summary>
    public string Title { get; set; } = string.Empty;
    /// <summary>Description shown on vouchers.</summary>
    public string? Description { get; set; }
    /// <summary>Product or service.</summary>
    public ArticleType Type { get; set; } = ArticleType.Service;
    /// <summary>Your article number.</summary>
    public string? ArticleNumber { get; set; }
    /// <summary>GTIN / EAN.</summary>
    public string? Gtin { get; set; }
    /// <summary>Internal note.</summary>
    public string? Note { get; set; }
    /// <summary>Unit, e.g. "Stück" or "Stunde".</summary>
    public string UnitName { get; set; } = "Stück";
    /// <summary>Price.</summary>
    public ArticlePrice Price { get; set; } = new();
}

/// <summary>Article price.</summary>
public sealed class ArticlePrice
{
    /// <summary>Net price.</summary>
    public decimal? NetPrice { get; set; }
    /// <summary>Gross price.</summary>
    public decimal? GrossPrice { get; set; }
    /// <summary>Which of the two prices is authoritative.</summary>
    public LeadingPrice LeadingPrice { get; set; } = LeadingPrice.Net;
    /// <summary>Tax rate in percent: 0, 7 or 19.</summary>
    public decimal TaxRate { get; set; } = 19;
}
