using System;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System.Diagnostics;

namespace WebsearchExtension;

public class OpenSearchResult : InvokableCommand
{
    public Uri? Url => _url;
    public string? Input => _input;

    private readonly Uri? _url;
    private readonly string? _input;

    public OpenSearchResult(string input)
    {
        _input = input;
    }

    public OpenSearchResult(Uri url)
    {
        _url = url;
    }

    public override CommandResult Invoke()
    {
        try
        {
            Process.Start(new ProcessStartInfo(_input ?? _url.ToString()) { UseShellExecute = true });
            return CommandResult.Hide();
        }
        catch
        {
            return CommandResult.ShowToast("Failed to open URL");
        }
    }
}