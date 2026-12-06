using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// The websites the reader turned the dictionary off on, kept in the Notebook. On a page of
/// one, nothing starts a Lookup and nothing is saved. The extension keeps a copy with the
/// switches (<see cref="LookupSwitches"/>); the app checks again, for a page whose copy is old.
/// </summary>
/// <remarks>
/// <para>
/// A site is a host, in lower case, without "www.": "example.com". It covers its own pages
/// and those of every host under it: "www.example.com", "news.example.com". The extension
/// compares a page's host with the list the same way (<c>isSiteOff</c> in content/settings.js),
/// and names a page's site the same way too (<c>thisSite</c> there, <c>siteOf</c> in background.js).
/// </para>
/// <para>Read from the Notebook once and then kept here, as the switches are.</para>
/// </remarks>
public sealed class SitesOff
{
    /// <summary>The longest address the reader can type for a site: far more than any host needs.</summary>
    private const int AddressLength = 2048;

    private readonly Notebook _notebook;
    private readonly Lock _oneAtATime = new();
    private volatile IReadOnlyList<string> _now;

    public SitesOff(Notebook notebook)
    {
        _notebook = notebook;
        _now = notebook.SitesOff();
    }

    /// <summary>The sites turned off, A to Z.</summary>
    public IReadOnlyList<string> Now => _now;

    /// <summary>Raised after a site was turned off or back on, on the thread that did it.</summary>
    public event Action? Changed;

    /// <summary>
    /// The site an address names: its host, in lower case, without "www." when what follows
    /// is still a website's name ("www.com" stays). The reader may type it with or without
    /// "https://", a path or a port. Null when the text names no host.
    /// </summary>
    public static string? SiteOf(string? address)
    {
        var host = HostOf(address);
        return host is not null && host.StartsWith("www.", StringComparison.Ordinal) && host.IndexOf('.', 4) > 0 ? host[4..] : host;
    }

    /// <summary>Whether the dictionary is off on the page at this address (or on this host).</summary>
    public bool Covers(string? address) =>
        HostOf(address) is { } host && _now.Any(site => host == site || host.EndsWith($".{site}", StringComparison.Ordinal));

    /// <summary>
    /// Turns the dictionary off on the site an address names. False when the address names
    /// no site; true when the site is off now, also when it was off already.
    /// </summary>
    public bool TurnOff(string? address)
    {
        if (SiteOf(address) is not { } site) return false;
        Change(() => _notebook.TurnSiteOff(site));
        return true;
    }

    /// <summary>
    /// Turns the dictionary back on on a site. False when the text names no site; true
    /// when the site is on now, also when it wasn't off.
    /// </summary>
    public bool TurnOn(string? site)
    {
        if (SiteOf(site) is not { } named) return false;
        Change(() => _notebook.TurnSiteOn(named));
        return true;
    }

    /// <summary>Makes a change in the Notebook and, when it changed something, reads the list again and says so.</summary>
    /// <param name="change">Gives back whether it changed something.</param>
    private void Change(Func<bool> change)
    {
        bool changed;
        lock (_oneAtATime)
        {
            changed = change();
            if (changed) _now = _notebook.SitesOff();
        }
        if (changed) Changed?.Invoke();
    }

    /// <summary>
    /// The host an address names, in lower case and without the dot that may end it, as the
    /// browser writes it: a name of the web in its ASCII form ("xn--bcher-kva.de"), an IPv6
    /// address in brackets. Null when the text names no host.
    /// </summary>
    private static string? HostOf(string? address)
    {
        var text = address?.Trim() ?? "";
        if (text.Length is 0 or > AddressLength) return null;
        if (!text.Contains("://", StringComparison.Ordinal)) text = $"http://{text}";
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)) return null;
        var host = uri.HostNameType switch
        {
            UriHostNameType.Dns => uri.IdnHost,
            UriHostNameType.IPv4 or UriHostNameType.IPv6 => uri.Host,
            _ => "",
        };
        host = host.TrimEnd('.').ToLowerInvariant();
        return host.Length > 0 ? host : null;
    }
}
