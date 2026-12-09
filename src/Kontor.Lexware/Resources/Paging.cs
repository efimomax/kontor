using System.Runtime.CompilerServices;
using Kontor.Lexware.Models;

namespace Kontor.Lexware.Resources;

/// <summary>Helpers for walking through paged listings.</summary>
public static class Paging
{
    /// <summary>
    /// Lexware stops returning results after 10 000 entries in one listing; narrow the
    /// filter (e.g. by date) to get past that.
    /// </summary>
    public const int MaxSearchWindow = 10_000;

    /// <summary>Enumerates all items of a paged listing, requesting pages on demand.</summary>
    public static async IAsyncEnumerable<T> EnumerateAsync<T>(
        Func<PageRequest, CancellationToken, Task<LexwarePage<T>>> fetchPage,
        int pageSize = PageRequest.MaxSize,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fetchPage);
        var page = 0;
        while (true)
        {
            var result = await fetchPage(new PageRequest(page, pageSize), cancellationToken).ConfigureAwait(false);
            foreach (var item in result.Content)
            {
                yield return item;
            }

            if (result.Last || result.Content.Count == 0 || page + 1 >= result.TotalPages)
            {
                yield break;
            }

            page++;
        }
    }
}
