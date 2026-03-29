using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nager.PublicSuffix;
using Nager.PublicSuffix.RuleProviders;
using Nager.PublicSuffix.RuleProviders.CacheProviders;

namespace WebsearchExtension;

public class GoogleSearchEngine : ISearchEngine
{
    public string Id => "google";
    public string Name => "Google";
    public string Icon => "https://www.google.com/favicon.ico";

    private DomainParser? _parser;

    public async Task<IEnumerable<IListItem>> FetchResultsAsync(string query, HttpClient httpClient, CancellationToken token)
    {
        // using Google Autocomplete API
        string response = await httpClient.GetStringAsync($"https://suggestqueries.google.com/complete/search?client=chrome&q={Uri.EscapeDataString(query)}", token);

        using JsonDocument json = JsonDocument.Parse(response);
        List<ListItem> items = new List<ListItem>();

        // Suggestions
        if (json.RootElement.GetArrayLength() >= 2)
        {
            if (_parser is null)
            {
                CachedHttpRuleProvider cachedHttpRuleProvider = new CachedHttpRuleProvider(new LocalFileSystemCacheProvider(), httpClient);
                await cachedHttpRuleProvider.BuildAsync(false, token);
                _parser = new DomainParser(cachedHttpRuleProvider);
            }

            JsonElement suggestions = json.RootElement[1];
            foreach (JsonElement suggestion in suggestions.EnumerateArray())
            {
                string? suggestionText = suggestion.GetString();
                if (!string.IsNullOrEmpty(suggestionText))
                {
                    try
                    {
                        DomainInfo? domainInfo = _parser.Parse(suggestionText);
                        if (domainInfo != null && !string.IsNullOrEmpty(domainInfo.RegistrableDomain))
                        {
                            Uri url = new Uri(suggestionText);
                            string faviconUrl = $"https://www.google.com/s2/favicons?sz=64&domain_url={Uri.EscapeDataString(url.AbsoluteUri)}";

                            items.Add(new ListItem(new OpenSearchResult(url))
                            {
                                Title = domainInfo.Domain,
                                Subtitle = suggestionText,
                                Icon = new IconInfo(faviconUrl)
                            });
                        }
                    }
                    catch { /* Ignore parsing errors, not a domain */ }
                }
            }
        }

        // Fallback
        string searchUrl = $"https://www.google.com/search?q={Uri.EscapeDataString(query)}";
        ListItem generalFallback = new ListItem(new OpenSearchResult(searchUrl))
        {
            Title = $"Search for '{query}' on Google",
            Subtitle = "Open Google search results page",
            Icon = new IconInfo("https://www.google.com/favicon.ico")
        };

        return items.OrderBy(x => x.Command is OpenSearchResult { Url: not null } ? -1 : 0).Append(generalFallback);
    }
}