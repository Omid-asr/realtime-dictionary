namespace RealtimeDictionary;

/// <summary>
/// What the extension sends when the reader changes a setting on the page: pressing Ctrl
/// twice turns Dictionary Mode on or off, and "Turn off on this site" turns the dictionary
/// off on the page's website. A page can change nothing else.
/// </summary>
/// <param name="TurnOffSites">
/// The hosts of the pages where the reader clicked "Turn off on this site": one, or a few
/// that waited while the app wasn't running.
/// </param>
public sealed record PageSettingsChange(bool? DictionaryMode, IReadOnlyList<string>? TurnOffSites);

/// <summary>
/// The extension's copy of the settings: the three switches of how a Lookup starts, the
/// two choices the panel follows, its language and the size of its text, and the websites
/// where nothing starts.
/// </summary>
public sealed record PageSettings(
    bool Paused, bool DoubleClick, bool DictionaryMode, string ExplanationLanguage, string TextSize, IReadOnlyList<string> SitesOff)
{
    public static PageSettings Of(LookupSwitches switches, AppChoices choices, SitesOff sitesOff)
    {
        var (now, chosen) = (switches.Now, choices.Now);
        return new(now.Paused, now.DoubleClick, now.DictionaryMode, chosen.ExplanationLanguage, chosen.TextSize, sitesOff.Now);
    }
}
