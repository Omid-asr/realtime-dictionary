namespace RealtimeDictionary;

/// <summary>
/// What the extension sends when the reader changes a setting on the page: pressing Ctrl
/// twice turns Dictionary Mode on or off. A page can change nothing else.
/// </summary>
public sealed record PageSettingsChange(bool? DictionaryMode);

/// <summary>
/// The extension's copy of the settings: the three switches of how a Lookup starts, and the
/// two choices the panel follows, its language and the size of its text.
/// </summary>
public sealed record PageSettings(bool Paused, bool DoubleClick, bool DictionaryMode, string ExplanationLanguage, string TextSize)
{
    public static PageSettings Of(LookupSwitches switches, AppChoices choices)
    {
        var (now, chosen) = (switches.Now, choices.Now);
        return new(now.Paused, now.DoubleClick, now.DictionaryMode, chosen.ExplanationLanguage, chosen.TextSize);
    }
}
