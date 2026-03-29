using Microsoft.CommandPalette.Extensions;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace WebsearchExtension;

public interface ISearchEngine
{
    public abstract string Id { get; }
    public abstract string Name { get; }
    public abstract string Icon { get; }
    public abstract Task<IEnumerable<IListItem>> FetchResultsAsync(string query, HttpClient httpClient, CancellationToken token);
}