using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System;
using System.Collections.Generic;
using System.Linq;

namespace WebsearchExtension;

public class WebsearchFilters : Filters
{
    private readonly ISearchEngine[] _searchEngines;
    public ISearchEngine CurrentSearchEngine => _searchEngines.First(e => e.Id == CurrentFilterId);

    public WebsearchFilters(IEnumerable<ISearchEngine> searchEngines, ISearchEngine defaultEngine)
    {
        _searchEngines = searchEngines.ToArray();
        CurrentFilterId = defaultEngine.Id;
    }

    public override IFilterItem[] GetFilters()
    {
        return _searchEngines.Select(IFilterItem (searchEngine) => new Filter()
        {
            Id = searchEngine.Id,
            Name = searchEngine.Name,
            Icon = new IconInfo(searchEngine.Icon),
        }).ToArray();
    }
}