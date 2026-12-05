namespace RealtimeDictionary.Storage;

/// <summary>
/// What identifies a web page as a Reading Source: its address without the part after
/// "#" and without the parameters that only track where a visitor came from. Two links
/// to the same article are then one Reading Source.
/// </summary>
public static class ReadingSourceAddress
{
    private const int MaxLength = 2000;

    private static readonly HashSet<string> TrackingParameters =
    [
        "fbclid", "gclid", "dclid", "gbraid", "wbraid", "msclkid", "yclid", "twclid", "ttclid", "igshid",
        "mc_cid", "mc_eid", "_hsenc", "_hsmi", "_ga", "_gl", "mkt_tok", "srsltid",
    ];

    /// <summary>The address that identifies the page, or null when this is not a web address.</summary>
    public static string? Of(string? pageUrl)
    {
        if (!Uri.TryCreate(pageUrl, UriKind.Absolute, out var page)) return null;
        if (page.Scheme != Uri.UriSchemeHttp && page.Scheme != Uri.UriSchemeHttps) return null;

        var kept = page.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(parameter => !IsTracking(parameter.Split('=')[0]))
            .ToList();
        var address = page.GetLeftPart(UriPartial.Path) + (kept.Count > 0 ? "?" + string.Join("&", kept) : "");
        return address.Length > MaxLength ? address[..MaxLength] : address;
    }

    private static bool IsTracking(string name)
    {
        name = Uri.UnescapeDataString(name).ToLowerInvariant();
        return name.StartsWith("utm_", StringComparison.Ordinal) || TrackingParameters.Contains(name);
    }
}
