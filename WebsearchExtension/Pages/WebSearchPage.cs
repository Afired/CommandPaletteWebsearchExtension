using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;

namespace WebsearchExtension;

public class WebsearchPage : DynamicListPage
{
    private static readonly HttpClient _httpClient = new();
    private readonly Lock _resultsLock = new();
    private List<IListItem> _results = [ ];
    private CancellationTokenSource? _searchCts;
    private const string BaseTitle = "Websearch";

    private readonly ISearchEngine[] _engines =
    [
        new GoogleSearchEngine(),
        new DuckDuckGoSearchEngine(),
    ];

    public WebsearchPage()
    {
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");
        Title = BaseTitle;
        Name = "Websearch";

        WebsearchFilters searchFilters = new WebsearchFilters(_engines, _engines.First());
        searchFilters.PropChanged += (object sender, IPropChangedEventArgs args) => 
        {
            // When filter changes, refresh the current search if it exists
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                UpdateSearchText(SearchText, SearchText);
            }
            RaiseItemsChanged();
        };
        Filters = searchFilters;

        // Preload icons
        Task.Run(async () =>
        {
            foreach (ISearchEngine engine in _engines)
            {
                try
                {
                    await _httpClient.GetAsync(engine.Icon);
                }
                catch { /* Ignore preloading errors */ }
            }
        });
    }

    private void SetStatus(string? status)
    {
        if (string.IsNullOrEmpty(status))
        {
            Title = BaseTitle;
        }
        else
        {
            Title = $"{BaseTitle} ({status})";
        }
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        CancellationTokenSource? oldCts = _searchCts;
        _searchCts = new CancellationTokenSource();
        oldCts?.Cancel();
        oldCts?.Dispose();

        if (string.IsNullOrWhiteSpace(newSearch))
        {
            IsLoading = false;
            SetStatus(null);
            using (_resultsLock.EnterScope())
            {
                _results.Clear();
            }
            RaiseItemsChanged();
            return;
        }

        CancellationToken token = _searchCts.Token;
        IsLoading = true;
        SetStatus("Searching...");
        RaiseItemsChanged();

        Task.Run(async () =>
        {
            try
            {
                await Task.Delay(300, token); // Debounce
                List<IListItem> itemsList = (await FetchResultsAsync(newSearch, token)).ToList();

                using (_resultsLock.EnterScope())
                {
                    _results = itemsList;
                }
                
                SetStatus($"{_results.Count} results");
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex)
            {
                using (_resultsLock.EnterScope())
                {
                    _results = [new ListItem(new NoOpCommand()) { Title = "Error fetching results", Subtitle = ex.Message }];
                }
                SetStatus("Search error");
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    IsLoading = false;
                    RaiseItemsChanged();
                }
            }
        }, token);
    }

    public override IListItem[] GetItems()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            WebsearchFilters websearchFilters = (WebsearchFilters) Filters!;
            return [new ListItem(new NoOpCommand()) { Title = $"Type to search the web with {websearchFilters.CurrentSearchEngine.Name}..." }];
        }

        using (_resultsLock.EnterScope())
        {
            return _results.ToArray();
        }
    }

    private async Task<IEnumerable<IListItem>> FetchResultsAsync(string query, CancellationToken token)
    {
        WebsearchFilters websearchFilters = (WebsearchFilters) Filters!;
        return await websearchFilters.CurrentSearchEngine.FetchResultsAsync(query, _httpClient, token);
    }
}