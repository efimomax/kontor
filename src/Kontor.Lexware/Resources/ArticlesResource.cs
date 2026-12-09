using Kontor.Lexware.Http;
using Kontor.Lexware.Models;

namespace Kontor.Lexware.Resources;

/// <summary>Filter for the article list.</summary>
public sealed class ArticleQuery
{
    /// <summary>Exact article number.</summary>
    public string? ArticleNumber { get; set; }
    /// <summary>Exact GTIN.</summary>
    public string? Gtin { get; set; }
    /// <summary>Product or service.</summary>
    public ArticleType? Type { get; set; }
}

/// <summary>Products and services.</summary>
public sealed class ArticlesResource
{
    private const string Path = "v1/articles";
    private readonly LexwareConnection _connection;

    internal ArticlesResource(LexwareConnection connection) => _connection = connection;

    /// <summary>Creates an article.</summary>
    public Task<ResourceReference> CreateAsync(Article article, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(article);
        return _connection.PostAsync<ResourceReference>(Path, article, cancellationToken);
    }

    /// <summary>Gets an article by id.</summary>
    public Task<Article> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        _connection.GetAsync<Article>($"{Path}/{id}", cancellationToken);

    /// <summary>Replaces an article; <see cref="VersionedResource.Version"/> must be current.</summary>
    public Task<ResourceReference> UpdateAsync(Article article, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(article);
        var id = article.Id ?? throw new ArgumentException("Article.Id is required for an update.", nameof(article));
        return _connection.PutAsync<ResourceReference>($"{Path}/{id}", article, cancellationToken);
    }

    /// <summary>Deletes an article.</summary>
    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _connection.DeleteAsync($"{Path}/{id}", cancellationToken);

    /// <summary>Lists one page of articles.</summary>
    public Task<LexwarePage<Article>> ListAsync(ArticleQuery? query = null, PageRequest? page = null, CancellationToken cancellationToken = default)
    {
        page ??= new PageRequest();
        page.Validate();
        var q = new Query()
            .Add("articleNumber", query?.ArticleNumber)
            .Add("gtin", query?.Gtin)
            .Add("type", query?.Type?.Value)
            .Add("page", page.Page)
            .Add("size", page.Size);
        return _connection.GetAsync<LexwarePage<Article>>(Path + q, cancellationToken);
    }

    /// <summary>Enumerates all articles matching the filter.</summary>
    public IAsyncEnumerable<Article> EnumerateAsync(ArticleQuery? query = null, CancellationToken cancellationToken = default) =>
        Paging.EnumerateAsync((p, ct) => ListAsync(query, p, ct), cancellationToken: cancellationToken);
}
