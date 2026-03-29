using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace WebsearchExtension;

internal sealed class DuckDuckGoSearchEngine : ISearchEngine
{
    public string Id => "duckduckgo";
    public string Name => "DuckDuckGo";
    public string Icon => "https://duckduckgo.com/favicon.ico";

    public async Task<IEnumerable<IListItem>> FetchResultsAsync(string query, HttpClient httpClient, CancellationToken token)
    {
        string url = $"https://api.duckduckgo.com/?q={Uri.EscapeDataString(query)}&format=json";
        string response = await httpClient.GetStringAsync(url, token);
        
        using JsonDocument json = JsonDocument.Parse(response);
        List<IListItem> items = new List<IListItem>();

        // Abstract
        if (json.RootElement.TryGetProperty("AbstractText", out JsonElement abstractTextElement) &&
            json.RootElement.TryGetProperty("AbstractURL", out JsonElement abstractUrlElement))
        {
            string? text = abstractTextElement.GetString();
            string? abstractUrl = abstractUrlElement.GetString();
            if (!string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(abstractUrl))
            {
                items.Add(new ListItem(new OpenSearchResult(abstractUrl))
                {
                    Title = text,
                    Subtitle = abstractUrl,
                });
            }
        }

        // Related Topics
        if (json.RootElement.TryGetProperty("RelatedTopics", out JsonElement relatedTopics))
        {
            foreach (JsonElement topic in relatedTopics.EnumerateArray())
            {
                if (topic.TryGetProperty("Text", out JsonElement textElement) && topic.TryGetProperty("FirstURL", out JsonElement firstUrlElement))
                {
                    string? text = textElement.GetString();
                    string? abstractUrl = firstUrlElement.GetString();

                    if (!string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(abstractUrl))
                    {
                        items.Add(new ListItem(new OpenSearchResult(abstractUrl))
                        {
                            Title = text,
                            Subtitle = abstractUrl,
                        });
                    }
                }
            }
        }

        // Fallback
        items.Add(new ListItem(new OpenSearchResult($"https://duckduckgo.com/?q={Uri.EscapeDataString(query)}"))
        {
            Title = $"Search for '{query}' on DuckDuckGo",
            Subtitle = "View full search results"
        });

        return items;
    }
}