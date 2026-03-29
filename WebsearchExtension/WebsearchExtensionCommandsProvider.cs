using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace WebsearchExtension;

public class WebsearchExtensionCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _commands;

    public WebsearchExtensionCommandsProvider()
    {
        DisplayName = "Websearch";
        Icon = new IconInfo("https://www.google.com/favicon.ico");
        _commands =
        [
            new CommandItem(new WebsearchPage())
            {
                Title = "Search the Web",
                Icon = new IconInfo("https://www.google.com/favicon.ico"),
            },
        ];
    }

    public override ICommandItem[] TopLevelCommands()
    {
        return _commands;
    }
}