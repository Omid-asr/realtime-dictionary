namespace RealtimeDictionary;

/// <summary>
/// What the extension sends when the reader changes a setting on the page: pressing Ctrl
/// twice turns Dictionary Mode on or off, "Turn off on this site" turns the dictionary off on
/// the page's website, and dragging the panel leaves it somewhere. A page can change nothing
/// else.
/// </summary>
/// <param name="TurnOffSites">
/// The sites of the pages where the reader clicked "Turn off on this site": one, or a few
/// that waited while the app wasn't running.
/// </param>
/// <param name="PanelPosition">Where the reader last left the panel.</param>
public sealed record PageSettingsChange(bool? DictionaryMode, IReadOnlyList<string>? TurnOffSites, PanelPosition? PanelPosition);

/// <summary>
/// The extension's copy of the settings: the three switches of how a Lookup starts, the
/// two choices the panel follows, its language and the size of its text, the websites
/// where nothing starts, and where the reader left the panel (null: it finds its own place).
/// </summary>
public sealed record PageSettings(
    bool Paused, bool DoubleClick, bool DictionaryMode, string ExplanationLanguage, string TextSize,
    IReadOnlyList<string> SitesOff, PanelPosition? PanelPosition);
